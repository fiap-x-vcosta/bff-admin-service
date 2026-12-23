output "armor_policy_name" {
  description = "Nome da security policy global (GCPBackendPolicy.spec.default.securityPolicy)."
  value       = google_compute_security_policy.bff_admin.name
}

output "app_config_secret_id" {
  description = "Secret Manager id do JSON de app config do bff-admin."
  value       = google_secret_manager_secret.app_config.secret_id
}

output "runtime_service_account_email" {
  description = "GSA de runtime do bff-admin (WI no infra-k8s)."
  value       = local.runtime_sa_email
}
