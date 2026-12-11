## Unity

- Register the client with `builder.AddHttpClient()`. When the address differs per environment, build a `NetworkingSettings` in the game from its own environment check and pass it to `AddHttpClient(settings)`.
- Cancel requests on the main thread.
- `await` the call directly; the code after it continues on the main thread.
