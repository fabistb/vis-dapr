# Main

## Run
Requires the Dapr CLI (`dapr init`). Start the application together with its Dapr sidecar (see `dapr.yaml`):
```bash
cd Main
dapr run -f .
```
Stop it with `dapr stop -f .`.

# State Store
## Shared State
Dapr provides the option to share state between different applications. By default dapr only the application which writes the state can also access it.
However certain architectures might request sharing the state between different applications.
Dapr does this by setting the _keyPrefix_ value in the component. <br />

Currently available _keyPrefix_ values:
- appId (default)
- name
- namespace
- none

[Dapr Docs](https://docs.dapr.io/developing-applications/building-blocks/state-management/howto-share-state/)

In this example the application **main** sets the state while the application **second** reads the state.

# Outbox
Transactional outbox: a state write and the publish of an event happen atomically. The `outboxstatestore` component sets _outboxPublishPubsub_ and _outboxPublishTopic_, so every transaction on it also publishes to `outbox-orders` on `messagebus`.
Dapr recommends one outbox and one non-outbox component per store, hence the separate component next to `statestore`.

- `POST /api/v1.0/outbox`: the saved state is published.
- `POST /api/v1.0/outbox/projection`: state keeps the full order, the event only carries a projection (`outbox.projection`).
- `POST /api/v1.0/outbox/cloudevent`: overrides CloudEvent type, source and subject. daprd copies the state operation's metadata onto the CloudEvent as-is, so use the plain attribute names (`type`, `source`, `subject`, `datacontenttype`); the `cloudevent.*` keys from the .NET docs/SDK are not applied.
- `POST /api/v1.0/outbox/receive`: subscriber that logs the published event.

[Dapr Docs](https://docs.dapr.io/developing-applications/building-blocks/state-management/howto-outbox/)

# Binding
## Input binding
Dapr utilizes an _options_ request to determine if an application subscribes to an input binding.
If the application returns 2xx or 405. While both variants are valid for operations it might be preferable to return 2xx to reduce the amount of failed requests in the logs.
[Dapr Docs](https://docs.dapr.io/developing-applications/building-blocks/bindings/bindings-overview/#input-bindings)

# Cryptography
To ensure that the cryptography api is working, a private RSA key must be created and the `crypto.yaml` component must be updated.

Navigate to the folder where the keys should be created and run the following commands:
```bash
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:4096 -out cryptokey.pem
openssl rand -out symmetric-key-256 32
```

# Tests
```sh
cd Main
dotnet test --solution Main.sln
```
Docker is required: the integration tests start Dapr and Redis with Testcontainers.

Integration tests cover state store (incl. etag), shared state store, outbox (state, published order, projection and CloudEvent overrides), pub/sub publish, lock, jobs, configuration, conversation (`conversation.echo`) and actors.
Not covered by integration tests (unit tests only):
- Azure Blob binding and Service Bus binding: need real Azure resources.
- Cryptography: needs generated key files (see above).
- Secret store: `secretstore.yaml` points to a local file path that does not exist in the test container.
- Service invocation / resiliency: call the `second` app, which does not run in the test harness.
- Streaming pub/sub and pub/sub receive handlers: unit tests only.
