namespace CommonPhobia.Player
{
    /// <summary>
    /// Lo implementa el componente que sabe si el jugador está en el suelo
    /// (p. ej. GroundCheck). Permite que otros sistemas, como Transition,
    /// pregunten por el suelo sin depender de una clase concreta.
    /// </summary>
    public interface IGroundedProvider
    {
        bool IsGrounded { get; }
    }
}
