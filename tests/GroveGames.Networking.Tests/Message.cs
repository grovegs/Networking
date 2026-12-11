using GroveGames.Serialization;

namespace GroveGames.Networking.Tests;

[Schema]
public readonly struct Message
{
    public readonly string? Text;
    public readonly int Number;

    public Message(string? text, int number)
    {
        Text = text;
        Number = number;
    }
}
