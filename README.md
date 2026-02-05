# Azure Storage Event Relay

Relays messages from a source Azure Storage Queue to one or more target queues.

## Add TargetQueueNames

Update the list in `appsettings.json`:

```json
"IntegrationEventsFanOut": {
  "TargetQueueNames": [
    "integration-events-service-a",
    "integration-events-service-b",
    "integration-events-relay-history",
    "integration-events-new-target"
  ]
}
```

Or override via environment variables (array syntax):

```bash
IntegrationEventsFanOut__TargetQueueNames__0=integration-events-myaccount
IntegrationEventsFanOut__TargetQueueNames__1=integration-events-backend
IntegrationEventsFanOut__TargetQueueNames__2=integration-events-relay-history
IntegrationEventsFanOut__TargetQueueNames__3=integration-events-new-target
```

## Run In Docker

Using compose (recommended):

```bash
docker compose up --build
```

This uses the `Dockerfile` default connection string, which points to Azurite on the host via `host.docker.internal`.

To override config at runtime, pass environment variables:

```bash
docker run --rm \
  -e IntegrationEventsFanOut__ConnectionString="<your-connection-string>" \
  -e IntegrationEventsFanOut__SourceQueueName="integration-events" \
  -e IntegrationEventsFanOut__TargetQueueNames__0="integration-events-service-a" \
  -e IntegrationEventsFanOut__TargetQueueNames__1="integration-events-service-b" \
  azure-storage-event-relay
```

Build the image if you use `docker run` directly:

```bash
docker build -t azure-storage-event-relay .
```
