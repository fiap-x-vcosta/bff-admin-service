resource "google_compute_security_policy" "bff_admin" {
  name        = var.armor_policy_name
  project     = var.project_id
  description = "Rate limit estrito de auth no path público /bff-admin (Gateway of GKE global)."

  rule {
    action      = "throttle"
    priority    = 1000
    description = "Auth — limite estrito por IP"
    match {
      expr {
        expression = "request.path.matches('^/bff-admin/auth/')"
      }
    }
    rate_limit_options {
      conform_action = "allow"
      exceed_action  = "deny(429)"
      enforce_on_key = "IP"
      rate_limit_threshold {
        count        = var.strict_rate_limit_count
        interval_sec = var.rate_limit_interval_sec
      }
    }
  }

  rule {
    action      = "allow"
    priority    = 2147483647
    description = "default"
    match {
      versioned_expr = "SRC_IPS_V1"
      config {
        src_ip_ranges = ["*"]
      }
    }
  }
}
