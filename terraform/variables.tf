variable "project_id" {
  type        = string
  description = "GCP project ID da demo."
  default     = "fiap-x-vcosta"
}

variable "region" {
  type        = string
  description = "Região primária."
  default     = "us-central1"
}

variable "armor_policy_name" {
  type        = string
  description = "Nome da Cloud Armor global security policy (GCPBackendPolicy + Gateway of GKE)."
  default     = "bff-admin-armor"
}

variable "strict_rate_limit_count" {
  type        = number
  description = "Req/intervalo Armor para /bff-admin/auth/*."
  default     = 20
}

variable "rate_limit_interval_sec" {
  type        = number
  description = "Janela do rate limit Armor (segundos)."
  default     = 60
}
