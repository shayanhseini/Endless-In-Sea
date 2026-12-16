<?php
/**
 * Plugin Name: TopVision Game Licenses
 * Description: Issues and validates customer IDs and license keys for TopVision web games.
 * Version: 1.1.0
 * Author: TopVision
 * Requires at least: 6.4
 * Requires PHP: 7.4
 */

if (!defined('ABSPATH')) exit;

final class TopVision_Game_Licenses {
    const VERSION = '1.0.0';
    const NS = 'topvision-license/v1';
    private static $instance;

    public static function instance() {
        return self::$instance ?: (self::$instance = new self());
    }

    private function __construct() {
        add_action('admin_menu', array($this, 'admin_menu'));
        add_action('admin_post_tvl_create_license', array($this, 'create_license'));
        add_action('admin_post_tvl_set_status', array($this, 'set_status'));
        add_action('admin_post_tvl_rotate_key', array($this, 'rotate_key'));
        add_action('rest_api_init', array($this, 'register_routes'));
    }

    private static function licenses_table() { global $wpdb; return $wpdb->prefix . 'tvl_licenses'; }
    private static function devices_table() { global $wpdb; return $wpdb->prefix . 'tvl_devices'; }

    public static function activate() {
        global $wpdb;
        require_once ABSPATH . 'wp-admin/includes/upgrade.php';
        $charset = $wpdb->get_charset_collate();
        $licenses = self::licenses_table();
        $devices = self::devices_table();
        dbDelta("CREATE TABLE {$licenses} (
            id bigint(20) unsigned NOT NULL AUTO_INCREMENT,
            customer_id varchar(64) NOT NULL,
            license_hash char(64) NOT NULL,
            license_last4 varchar(4) NOT NULL,
            product_slug varchar(100) NOT NULL,
            status varchar(20) NOT NULL DEFAULT 'active',
            expires_at datetime NULL,
            max_devices smallint(5) unsigned NOT NULL DEFAULT 1,
            note text NULL,
            created_at datetime NOT NULL,
            updated_at datetime NOT NULL,
            last_seen_at datetime NULL,
            PRIMARY KEY (id),
            UNIQUE KEY customer_id (customer_id),
            KEY product_status (product_slug,status)
        ) {$charset};");
        dbDelta("CREATE TABLE {$devices} (
            id bigint(20) unsigned NOT NULL AUTO_INCREMENT,
            license_id bigint(20) unsigned NOT NULL,
            device_hash char(64) NOT NULL,
            first_seen_at datetime NOT NULL,
            last_seen_at datetime NOT NULL,
            PRIMARY KEY (id),
            UNIQUE KEY license_device (license_id,device_hash),
            KEY license_id (license_id)
        ) {$charset};");
        update_option('tvl_db_version', self::VERSION, false);
    }

    public function admin_menu() {
        add_menu_page('Game Licenses', 'Game Licenses', 'manage_options', 'topvision-game-licenses', array($this, 'admin_page'), 'dashicons-lock', 58);
    }

    private static function generate_customer_id() {
        return 'TV-' . strtoupper(substr(bin2hex(random_bytes(6)), 0, 12));
    }

    private static function generate_license_key() {
        $raw = strtoupper(substr(bin2hex(random_bytes(16)), 0, 24));
        return 'TVL-' . implode('-', str_split($raw, 4));
    }

    private static function normalize_secret($value) {
        $value = strtoupper((string) $value);
        $value = preg_replace('/[\x{200B}-\x{200F}\x{202A}-\x{202E}\x{2060}-\x{2069}\x{FEFF}]/u', '', $value);
        $value = preg_replace('/[\x{2010}-\x{2015}\x{2212}\x{FE58}\x{FE63}\x{FF0D}]/u', '-', $value);
        return preg_replace('/\s+/u', '', $value);
    }

    private static function hash_secret($value) {
        // Generated license keys have 96 bits of entropy. A stable digest avoids
        // invalidating every license when WordPress authentication salts rotate.
        return hash('sha256', self::normalize_secret($value));
    }

    private static function legacy_hash_secret($value) {
        return hash_hmac('sha256', strtoupper(trim((string) $value)), wp_salt('auth'));
    }

    public function create_license() {
        if (!current_user_can('manage_options')) wp_die('Forbidden', 403);
        check_admin_referer('tvl_create_license');
        global $wpdb;
        $product = sanitize_title(wp_unslash($_POST['product_slug'] ?? ''));
        $max_devices = max(1, min(100, absint($_POST['max_devices'] ?? 1)));
        $note = sanitize_textarea_field(wp_unslash($_POST['note'] ?? ''));
        $expires = sanitize_text_field(wp_unslash($_POST['expires_at'] ?? ''));
        $expires_db = null;
        if ($expires !== '') {
            $timestamp = strtotime($expires . ' 23:59:59');
            if ($timestamp) $expires_db = gmdate('Y-m-d H:i:s', $timestamp);
        }
        if (!$product) $product = 'endless-flying';
        do { $customer = self::generate_customer_id(); }
        while ($wpdb->get_var($wpdb->prepare('SELECT id FROM ' . self::licenses_table() . ' WHERE customer_id=%s', $customer)));
        $key = self::generate_license_key();
        $now = current_time('mysql', true);
        $ok = $wpdb->insert(self::licenses_table(), array(
            'customer_id' => $customer,
            'license_hash' => self::hash_secret($key),
            'license_last4' => substr(str_replace('-', '', $key), -4),
            'product_slug' => $product,
            'status' => 'active',
            'expires_at' => $expires_db,
            'max_devices' => $max_devices,
            'note' => $note,
            'created_at' => $now,
            'updated_at' => $now,
        ));
        if ($ok) set_transient('tvl_new_' . get_current_user_id(), array('customer' => $customer, 'key' => $key), 120);
        wp_safe_redirect(admin_url('admin.php?page=topvision-game-licenses&created=' . ($ok ? '1' : '0')));
        exit;
    }

    public function set_status() {
        if (!current_user_can('manage_options')) wp_die('Forbidden', 403);
        $id = absint($_POST['license_id'] ?? 0);
        check_admin_referer('tvl_status_' . $id);
        $status = sanitize_key($_POST['status'] ?? '');
        if (!in_array($status, array('active', 'suspended', 'revoked'), true)) wp_die('Invalid status', 400);
        global $wpdb;
        $wpdb->update(self::licenses_table(), array('status' => $status, 'updated_at' => current_time('mysql', true)), array('id' => $id));
        wp_safe_redirect(admin_url('admin.php?page=topvision-game-licenses'));
        exit;
    }

    public function rotate_key() {
        if (!current_user_can('manage_options')) wp_die('Forbidden', 403);
        $id = absint($_POST['license_id'] ?? 0);
        check_admin_referer('tvl_rotate_' . $id);
        global $wpdb;
        $key = self::generate_license_key();
        $ok = $wpdb->update(self::licenses_table(), array(
            'license_hash' => self::hash_secret($key),
            'license_last4' => substr(str_replace('-', '', $key), -4),
            'updated_at' => current_time('mysql', true),
        ), array('id' => $id));
        if ($ok !== false) {
            $wpdb->delete(self::devices_table(), array('license_id' => $id));
        }
        if ($ok !== false) set_transient('tvl_new_' . get_current_user_id(), array(
            'customer' => (string) $wpdb->get_var($wpdb->prepare('SELECT customer_id FROM ' . self::licenses_table() . ' WHERE id=%d', $id)),
            'key' => $key,
        ), 120);
        wp_safe_redirect(admin_url('admin.php?page=topvision-game-licenses&rotated=' . ($ok !== false ? '1' : '0')));
        exit;
    }

    public function register_routes() {
        register_rest_route(self::NS, '/validate', array(
            'methods' => 'POST',
            'callback' => array($this, 'validate_license'),
            'permission_callback' => '__return_true',
            'args' => array(
                'customerId' => array('required' => true, 'type' => 'string'),
                'licenseKey' => array('required' => true, 'type' => 'string'),
                'productSlug' => array('required' => true, 'type' => 'string'),
                'deviceId' => array('required' => true, 'type' => 'string'),
            ),
        ));
    }

    private function deny($code, $status = 403) {
        return new WP_REST_Response(array('authorized' => false, 'code' => $code, 'message' => 'اطلاعات مجوز معتبر نیست.'), $status);
    }

    public function validate_license(WP_REST_Request $request) {
        $ip = sanitize_text_field($_SERVER['REMOTE_ADDR'] ?? 'unknown');
        $rate_key = 'tvl_rate_' . substr(hash_hmac('sha256', $ip, wp_salt('nonce')), 0, 32);
        $attempts = (int) get_transient($rate_key);
        if ($attempts >= 30) return $this->deny('rate_limited', 429);
        set_transient($rate_key, $attempts + 1, 5 * MINUTE_IN_SECONDS);

        $customer = strtoupper(trim((string) $request->get_param('customerId')));
        $key = strtoupper(trim((string) $request->get_param('licenseKey')));
        $product = sanitize_title((string) $request->get_param('productSlug'));
        $device = trim((string) $request->get_param('deviceId'));
        if (strlen($customer) > 64 || strlen($key) > 128 || strlen($device) < 8 || strlen($device) > 200) return $this->deny('invalid_input', 400);

        global $wpdb;
        $license = $wpdb->get_row($wpdb->prepare(
            'SELECT * FROM ' . self::licenses_table() . ' WHERE customer_id=%s AND product_slug=%s LIMIT 1',
            $customer, $product
        ));
        if (!$license) return $this->deny('invalid_credentials', 401);
        $stable_match = hash_equals($license->license_hash, self::hash_secret($key));
        $legacy_match = hash_equals($license->license_hash, self::legacy_hash_secret($key));
        if (!$stable_match && !$legacy_match) return $this->deny('invalid_credentials', 401);
        if ($license->status !== 'active') return $this->deny('inactive');
        if ($license->expires_at && strtotime($license->expires_at . ' UTC') <= time()) return $this->deny('expired');

        $device_hash = hash_hmac('sha256', $device, wp_salt('secure_auth'));
        $devices_table = self::devices_table();
        $known = $wpdb->get_row($wpdb->prepare('SELECT id FROM ' . $devices_table . ' WHERE license_id=%d AND device_hash=%s', $license->id, $device_hash));
        $now = current_time('mysql', true);
        if ($known) {
            $wpdb->update($devices_table, array('last_seen_at' => $now), array('id' => $known->id));
        } else {
            $count = (int) $wpdb->get_var($wpdb->prepare('SELECT COUNT(*) FROM ' . $devices_table . ' WHERE license_id=%d', $license->id));
            if ($count >= (int) $license->max_devices) return $this->deny('device_limit');
            $wpdb->insert($devices_table, array('license_id' => $license->id, 'device_hash' => $device_hash, 'first_seen_at' => $now, 'last_seen_at' => $now));
        }
        $wpdb->update(self::licenses_table(), array('last_seen_at' => $now), array('id' => $license->id));
        $token_exp = time() + 300;
        $payload = $license->id . '|' . $token_exp . '|' . $device_hash;
        $token = rtrim(strtr(base64_encode($payload . '|' . hash_hmac('sha256', $payload, wp_salt('logged_in'))), '+/', '-_'), '=');
        return new WP_REST_Response(array(
            'authorized' => true,
            'customerId' => $license->customer_id,
            'productSlug' => $license->product_slug,
            'sessionToken' => $token,
            'expiresIn' => 300,
        ), 200);
    }

    public function admin_page() {
        if (!current_user_can('manage_options')) return;
        global $wpdb;
        $licenses = $wpdb->get_results('SELECT l.*, (SELECT COUNT(*) FROM ' . self::devices_table() . ' d WHERE d.license_id=l.id) AS device_count FROM ' . self::licenses_table() . ' l ORDER BY l.id DESC LIMIT 200');
        $new = get_transient('tvl_new_' . get_current_user_id());
        if ($new) delete_transient('tvl_new_' . get_current_user_id());
        ?>
        <div class="wrap"><h1>TopVision Game Licenses</h1>
        <?php if ($new): ?><div class="notice notice-success"><p><strong>این کلید فقط همین یک‌بار نمایش داده می‌شود؛ آن را برای خریدار ذخیره کنید.</strong></p><p>Customer ID: <code><?php echo esc_html($new['customer']); ?></code><br>License Key: <code><?php echo esc_html($new['key']); ?></code></p></div><?php endif; ?>
        <h2>ساخت مجوز جدید</h2>
        <form method="post" action="<?php echo esc_url(admin_url('admin-post.php')); ?>" style="background:#fff;padding:16px;max-width:760px;border:1px solid #ccd0d4">
          <input type="hidden" name="action" value="tvl_create_license"><?php wp_nonce_field('tvl_create_license'); ?>
          <table class="form-table"><tr><th>Product slug</th><td><input name="product_slug" value="endless-flying" required class="regular-text"></td></tr>
          <tr><th>حداکثر دستگاه</th><td><input name="max_devices" type="number" value="1" min="1" max="100"></td></tr>
          <tr><th>تاریخ انقضا</th><td><input name="expires_at" type="date"><p class="description">خالی بماند یعنی بدون انقضا.</p></td></tr>
          <tr><th>یادداشت داخلی</th><td><textarea name="note" rows="3" class="large-text"></textarea></td></tr></table>
          <?php submit_button('ساخت Customer ID و License Key'); ?>
        </form>
        <h2>مجوزها</h2><table class="widefat striped"><thead><tr><th>Customer ID</th><th>Product</th><th>کلید</th><th>وضعیت</th><th>دستگاه</th><th>انقضا</th><th>آخرین استفاده</th><th>عملیات</th></tr></thead><tbody>
        <?php if (!$licenses): ?><tr><td colspan="8">هنوز مجوزی ساخته نشده است.</td></tr><?php endif; ?>
        <?php foreach ($licenses as $row): ?><tr><td><code><?php echo esc_html($row->customer_id); ?></code></td><td><?php echo esc_html($row->product_slug); ?></td><td>•••• <?php echo esc_html($row->license_last4); ?></td><td><?php echo esc_html($row->status); ?></td><td><?php echo (int)$row->device_count; ?>/<?php echo (int)$row->max_devices; ?></td><td><?php echo esc_html($row->expires_at ?: '—'); ?></td><td><?php echo esc_html($row->last_seen_at ?: '—'); ?></td><td>
          <form method="post" action="<?php echo esc_url(admin_url('admin-post.php')); ?>" style="display:inline-block"><input type="hidden" name="action" value="tvl_set_status"><input type="hidden" name="license_id" value="<?php echo (int)$row->id; ?>"><?php wp_nonce_field('tvl_status_' . $row->id); ?><select name="status"><option value="active">active</option><option value="suspended">suspended</option><option value="revoked">revoked</option></select> <?php submit_button('ذخیره', 'secondary small', 'submit', false); ?></form>
          <form method="post" action="<?php echo esc_url(admin_url('admin-post.php')); ?>" style="display:inline-block;margin-inline-start:6px"><input type="hidden" name="action" value="tvl_rotate_key"><input type="hidden" name="license_id" value="<?php echo (int)$row->id; ?>"><?php wp_nonce_field('tvl_rotate_' . $row->id); ?><?php submit_button('ساخت کلید جایگزین', 'secondary small', 'submit', false); ?></form>
        </td></tr><?php endforeach; ?></tbody></table></div>
        <?php
    }
}

register_activation_hook(__FILE__, array('TopVision_Game_Licenses', 'activate'));
TopVision_Game_Licenses::instance();

