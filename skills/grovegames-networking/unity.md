## Unity

- Register the client with `builder.AddHttpClient()`. When the address differs per build profile, add an override to that profile under Project Settings > GroveGames > Networking > Build Profile Overrides; builds made with the profile, and the editor while it is active, then use the override without any code.
- Cancel requests on the main thread.
- `await` the call directly; the code after it continues on the main thread.
