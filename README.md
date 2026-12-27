# GroveGames.Networking

HTTP client in C# for games on Unity and .NET, with retries, access tokens and typed requests and responses.

[![Build Status](https://github.com/grovegs/Networking/actions/workflows/release.yml/badge.svg)](https://github.com/grovegs/Networking/actions/workflows/release.yml)
[![Checks](https://github.com/grovegs/Networking/actions/workflows/checks.yml/badge.svg)](https://github.com/grovegs/Networking/actions/workflows/checks.yml)
[![NuGet](https://img.shields.io/nuget/v/GroveGames.Networking)](https://www.nuget.org/packages/GroveGames.Networking)
[![Latest Release](https://img.shields.io/github/v/release/grovegs/Networking)](https://github.com/grovegs/Networking/releases/latest)

## Features

- One client for request and response calls: `GetAsync`, `PostAsync` and `PutAsync` return a result to check, never an exception for a failed request
- Bodies are written and read with GroveGames.Serialization (MessagePack by default)
- Sends again after a network failure or a `502`, `503` or `504` answer, for `GET` and `PUT` only
- An optional access token source attaches a token and is asked to replace it when the server answers `401`
- The engine only carries bytes: Unity uses `UnityWebRequest`, another engine implements one small interface
- A fake client for game tests

## Usage

```csharp
var result = await http.GetAsync<PlayerResponse>("/players/me", cancellationToken);

if (result.Error != HttpError.None)
{
    ShowRetry(result.Error, result.Status);
    return;
}

Show(result.Value);
```

| `HttpError`       | Meaning                                                           |
| ----------------- | ----------------------------------------------------------------- |
| `None`            | The server answered with success; `Value` holds the response      |
| `Cancelled`       | The cancellation token was cancelled                              |
| `NoConnection`    | The server could not be reached                                   |
| `Timeout`         | No answer within `HttpTimeoutSeconds`                             |
| `Refused`         | The server answered with a status outside 200 to 299, in `Status` |
| `InvalidResponse` | A success answer whose body is empty or is not the format         |
| `NoAccessToken`   | The access token source could not give a token; nothing was sent  |

### Sending again

`GET` and `PUT` are sent again after `NoConnection`, `Timeout` or a `502`, `503` or `504` answer, `HttpRetryDelaySeconds` apart, up to `HttpMaxAttempts` in total. `POST` is sent once: the server may already have acted on a request whose answer was lost.

### Access token

Pass an `IAccessTokenSource` to send a token with every request.

```csharp
public interface IAccessTokenSource
{
    ValueTask<AccessTokenResult> GetTokenAsync(CancellationToken cancellationToken);
    ValueTask<AccessTokenResult> ReplaceTokenAsync(string refusedToken, CancellationToken cancellationToken);
}
```

An `AccessTokenResult` is a token and an `HttpError`.

`GetTokenAsync` returns the token to send, or no token to send none. When it returns an error, for example `NoConnection` because signing in could not reach the server, nothing is sent and the call returns that error.

When the server answers `401`, the client calls `ReplaceTokenAsync` with the token that was refused. A new token is sent once more with the same request, whatever the verb. No token, or the error `Refused`, returns the `401` as it is; any other error is returned in its place. Several requests can be refused at the same time; compare `refusedToken` with the current token so that only the first one gets a new token.

### Settings

| Setting                 | Meaning                                                                                  |
| ----------------------- | ---------------------------------------------------------------------------------------- |
| `HttpBaseAddress`       | Put in front of every path as it is: no trailing slash here, a leading slash on the path |
| `HttpTimeoutSeconds`    | How long one attempt may take                                                            |
| `HttpMaxAttempts`       | Attempts in total for `GET` and `PUT`                                                    |
| `HttpRetryDelaySeconds` | Wait between attempts                                                                    |

## .NET

### Installation

```bash
dotnet add package GroveGames.Networking
```

### Usage

Implement `IHttpTransport` for the platform, then create the client.

```csharp
using GroveGames.Networking;
using GroveGames.Serialization;

var settings = new NetworkingSettings("https://api.example.com", 10f, 3, 1f);
var http = new HttpClient(transport, new MessagePackSerializer(), HttpMediaType.MessagePack, settings, null);
```

A transport sends one request and writes the answer's bytes into the buffer it is given. It returns the status, or an error when no answer arrived; it never throws for a failed request.

## Unity

### Installation

1. Install the core package via [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity):
    - Open Window > NuGet > Manage NuGet Packages
    - Search for `GroveGames.Networking` and install

2. Add the Unity package via Git URL:
    - Open Package Manager (Window > Package Manager)
    - Click "+" > "Add package from git URL"
    - Enter: `https://github.com/grovegs/Networking.git?path=src/GroveGames.Networking.Unity/Packages/com.grovegames.networking`

3. Create a `csc.rsp` file in your `Assets/` directory with the following content to enable C# 10 features:

    ```text
    -langversion:10
    -nullable:enable
    ```

### Usage

Set the address under Project Settings > GroveGames > Networking, then create the client.

```csharp
using GroveGames.Networking;
using GroveGames.Networking.Unity;

IHttpClient http = new UnityHttpClient();
```

`UnityHttpClient` is the shared `HttpClient` over `UnityHttpTransport`, with MessagePack bodies and the settings asset. Pass an `INetworkingSettings` to use other settings, and an `IAccessTokenSource` to send a token.

Cancel a request on the main thread: cancelling aborts the `UnityWebRequest`.

### Settings per build profile

A build profile can carry its own copy of the settings, for example another address for development builds. Under Project Settings > GroveGames > Networking, the Build Profile Overrides section lists the project's build profiles: add an override to a profile and edit its values there.

- A build made with a profile uses that profile's override. A profile without one uses the settings above.
- In the editor, the active profile's override is used.
- The override is stored inside the build profile asset.

### GroveGames.DependencyInjection

```csharp
builder.AddHttpClient();
builder.AddHttpClient(settings);
builder.AddHttpClient(settings, resolver => resolver.Resolve<IAccessTokenSource>());
```

The first uses the settings asset, or the build profile's override when it has one.

### Testing

`FakeHttpClient` in the `GroveGames.Networking.Unity.Testing` assembly answers by path and records what was sent.

```csharp
var http = new FakeHttpClient();
http.Answer("/players/me", new PlayerResponse(...));
http.Fail("/games", HttpError.Refused, 409);
```

A path with no answer returns `NoConnection`.

## Development

### Project Structure

- `src/GroveGames.Networking/` - Core .NET library (`net10.0`, `net9.0`, `net8.0`, `netstandard2.1`)
- `src/GroveGames.Networking.Unity/` - Unity package
- `tests/` - xUnit tests
- `sandbox/` - Sample applications for testing

### Commands

```bash
dotnet build                        # Build all projects
dotnet format                       # Format code
dotnet test                         # Run tests
dotnet pack -c Release              # Create NuGet packages
```

### Requirements

- .NET 10.0 SDK

## Contributing

Contributions are welcome. Please read the [contribution guide](https://github.com/grovegs/.github/blob/main/CONTRIBUTING.md) first.

## License

Copyright © Grove Games. GroveGames.Networking is open source under the [MIT license](LICENSE).

[![Grove Games](https://raw.githubusercontent.com/grovegs/.github/main/images/grove-games.svg)](https://grove.gs)
