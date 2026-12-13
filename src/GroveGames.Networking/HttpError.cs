namespace GroveGames.Networking;

public enum HttpError : byte
{
    None,
    Cancelled,
    NoConnection,
    Timeout,
    Refused,
    InvalidResponse,
    NoAccessToken
}
