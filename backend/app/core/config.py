"""Configuração centralizada do HotelGest e dados institucionais fictícios."""

from functools import lru_cache
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """Definições carregadas a partir de variáveis de ambiente (.env)."""

    DATABASE_URL: str = "sqlite:///./hotelgest.db"
    JWT_SECRET: str = "palmeiras-suite-hotel-dev-secret-change-in-production"
    JWT_ALGORITHM: str = "HS256"
    JWT_EXPIRE_MINUTES: int = 480
    INTEGRACAO_M2: bool = False
    M2_BASE_URL: str = "http://localhost:8000/api/restaurante"
    CORS_ORIGINS: str = "http://localhost:5173,http://127.0.0.1:5173"

    # Regras configuráveis do M1
    CANCELAMENTO_SEM_PENALIZACAO_HORAS: int = 24
    MAX_TENTATIVAS_LOGIN: int = 5
    BLOQUEIO_LOGIN_MINUTOS: int = 5

    model_config = SettingsConfigDict(env_file=".env", env_file_encoding="utf-8", extra="ignore")

    @property
    def cors_origins_list(self) -> list[str]:
        return [origin.strip() for origin in self.CORS_ORIGINS.split(",") if origin.strip()]


@lru_cache
def get_settings() -> Settings:
    return Settings()


# Dados institucionais fictícios (único ponto de verdade para o site e seed)
HOTEL_INFO = {
    "nome": "Palmeiras Suite Hotel",
    "subtitulo": "Talatona · Luanda Sul",
    "morada": "Avenida Pedro de Castro Van-Dúnem Loy, Lote 14, Talatona, Luanda Sul, Angola",
    "telefone": "+244 222 000 100",
    "telefone_reservas": "+244 923 000 101",
    "email": "reservas@palmeirassuite.ao",
    "email_eventos": "eventos@palmeirassuite.ao",
    "coordenadas": {"lat": -8.9167, "lng": 13.1833},
    "horario_checkin": "14:00",
    "horario_checkout": "12:00",
    "moeda": "AOA",
    "simbolo_moeda": "Kz",
    "redes_sociais": {
        "instagram": "https://instagram.com/palmeirassuite.exemplo",
        "linkedin": "https://linkedin.com/company/palmeirassuite-exemplo",
        "facebook": "https://facebook.com/palmeirassuite.exemplo",
    },
    "espacos_gastronomia": [
        {
            "id": "atlantico",
            "nome_pt": "Restaurante Atlântico & Miradouro",
            "nome_en": "Atlântico & Miradouro Restaurant",
            "tipo_pt": "Cozinha Internacional e Angolana Contemporânea",
            "tipo_en": "International & Contemporary Angolan Cuisine",
            "horario": "06:30 – 23:00",
            "descricao_pt": (
                "Produtos frescos da costa angolana preparados com técnica contemporânea, "
                "numa sala luminosa aberta para a brisa do Atlântico."
            ),
            "descricao_en": (
                "Fresh catch from the Angolan coast prepared with contemporary technique "
                "in a sunlit dining room open to the Atlantic breeze."
            ),
            "imagem": "/img/restaurante-principal.jpg",
            "brevemente": False,
        },
        {
            "id": "kuro",
            "nome_pt": "Kuro Sushi & Robata",
            "nome_en": "Kuro Sushi & Robata",
            "tipo_pt": "Gastronomia Japonesa",
            "tipo_en": "Japanese Gastronomy",
            "horario": "18:30 – 23:30",
            "descricao_pt": (
                "Balcão íntimo de sushi e grelha robata com peixe do dia, cortes seleccionados "
                "e carta cuidada de sakes e chás."
            ),
            "descricao_en": (
                "Intimate sushi counter and robata grill featuring daily catch, selected cuts, "
                "and a curated list of sakes and teas."
            ),
            "imagem": "/img/restaurante-japones.jpg",
            "brevemente": False,
        },
        {
            "id": "cacau",
            "nome_pt": "Atelier do Cacau — Chocolataria",
            "nome_en": "Atelier do Cacau — Chocolaterie",
            "tipo_pt": "Chocolataria Artesanal & Pastelaria Fina",
            "tipo_en": "Artisanal Chocolates & Fine Pastry",
            "horario": "10:00 – 20:00",
            "descricao_pt": (
                "Cacau de origem africana trabalhado em bombons, tabletes e sobremesas de autor "
                "para saborear no terraço."
            ),
            "descricao_en": (
                "African single-origin cocoa crafted into pralines, bars, and signature pastries "
                "to enjoy on the terrace."
            ),
            "imagem": "/img/chocolataria.jpg",
            "brevemente": True,
        },
    ],
}
