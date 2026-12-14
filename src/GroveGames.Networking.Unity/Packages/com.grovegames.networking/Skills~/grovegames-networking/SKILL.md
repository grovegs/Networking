---
name: grovegames-networking
description: Rules for using GroveGames.Networking in game code. Use when sending a request to a server, handling a failed request, attaching or refreshing an access token, or testing code that talks to a server.
---

# Using GroveGames.Networking

Rules for game code that uses this package. They hold in every game. The API is in the package's `README.md`.

- Take `IHttpClient` from the container or a constructor. Never create a transport or a web request in game code.
- Check `result.Error` before reading `result.Value`. A failed request is a result, not an exception; do not wrap a call in `try`/`catch`.
- `NoConnection` and `Timeout` are ordinary on a phone. Show a way to try again; do not log them as errors.
- Read `result.Status` only when `Error` is `Refused`.
- Pass a `CancellationToken` that ends with the screen or scene that asked, so an answer never reaches something already closed.
- A path starts with `/`. The base address comes from settings; never write a full address in a call.
- `POST` is sent once. If a lost answer matters, make the call safe to repeat on the server or ask the server what happened; do not loop around `PostAsync`.
- An `IAccessTokenSource` replaces a refused token one at a time: in `ReplaceTokenAsync`, if `refusedToken` is no longer the current token, another request already replaced it, so return the current token without getting a new one again.
- An `IAccessTokenSource` that cannot reach the server returns that error, never a missing token: the caller must be able to tell being offline from being refused.
- In tests use `FakeHttpClient`: `Answer` a path with a value, `Fail` it with an error, and assert on `SentPaths` and `SentRequests`.

## Unity

- Register the client with `builder.AddHttpClient()`. When the address differs per build profile, add an override to that profile under Project Settings > GroveGames > Networking > Build Profile Overrides; builds made with the profile, and the editor while it is active, then use the override without any code.
- Cancel requests on the main thread.
- `await` the call directly; the code after it continues on the main thread.
