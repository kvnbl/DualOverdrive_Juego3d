public static class CapasJuego
{
    // Default, la capa antigua de plataformas y Suelo.
    public const int Escenario = (1 << 0) | (1 << 4) | (1 << 7);
    public const int Jugador = 1 << 3;
    public const int DisparoEnemigo = Escenario | Jugador;
}
