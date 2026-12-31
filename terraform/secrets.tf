locals {
  app_config = jsonencode({
    Downstream__Autenticacao__BaseUrl        = "http://autenticacao-service.fiap-x.svc.cluster.local"
    Downstream__Assinatura__BaseUrl          = "http://assinatura-service.fiap-x.svc.cluster.local"
    Downstream__Upload__BaseUrl              = "http://upload-service.fiap-x.svc.cluster.local"
    Downstream__Autenticacao__TimeoutSeconds = "5"
    Downstream__Assinatura__TimeoutSeconds   = "5"
    Downstream__Upload__TimeoutSeconds       = "5"
  })
}

resource "google_secret_manager_secret" "app_config" {
  secret_id = "bff-admin-service-app-config"
  project   = var.project_id

  labels = {
    service = "bff-admin-service"
  }

  replication {
    auto {}
  }
}

resource "google_secret_manager_secret_version" "app_config" {
  secret      = google_secret_manager_secret.app_config.id
  secret_data = local.app_config
}
