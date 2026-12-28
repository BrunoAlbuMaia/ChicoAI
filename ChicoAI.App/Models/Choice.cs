namespace ChicoAI.App.Models;

/// <summary>Uma escolha possível em uma lista: o nome mostrado e o valor que ela representa.</summary>
public sealed record Choice<T>(string Name, T Value);
