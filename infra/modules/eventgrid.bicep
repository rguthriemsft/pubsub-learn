// ============================================================================
// Module: Event Grid Custom Topic + Event Subscription
// Constitution §7.2 — Custom Topic (~$0.60/M events); pay-per-event, no idle cost
// Constitution §7.4 — Resource authorized by infrastructure spec (infra-001)
// Constitution §9.2 — Template references infrastructure specification
//
// Design: Uses a Custom Topic (not System Topic) per constitution §7.2.
// The subscription targets a Function App webhook endpoint.
// System Topic approach was considered but Custom Topic gives us full
// control over event schema and decouples from any specific Azure resource.
// ============================================================================

@description('Azure region for the Event Grid resources.')
param location string

@description('Environment name used in resource naming (e.g., dev, prod).')
param environmentName string

@description('Tags to apply to all resources in this module.')
param tags object

@description('Unique suffix derived from uniqueString(resourceGroup().id) for globally unique naming.')
param uniqueSuffix string

@description('Resource ID of the Function App used as the webhook subscription endpoint.')
param functionAppId string

@description('Default hostname of the Function App for constructing the webhook URL.')
param functionAppDefaultHostName string

// Derive the Function App resource name from its ID for the existing reference.
// Resource ID format: /subscriptions/{sub}/resourceGroups/{rg}/providers/Microsoft.Web/sites/{name}
var functionAppResourceName = split(functionAppId, '/')[8]

// Constitution §7.2 — Event Grid Custom Topic authorized; pay-per-event pricing
resource eventGridTopic 'Microsoft.EventGrid/topics@2024-06-01-preview' = {
  name: 'evgt-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'eventgrid'
    environment: environmentName
  })
  properties: {
    inputSchema: 'EventGridSchema'
    publicNetworkAccess: 'Enabled'
  }
}

// Reference the existing Function App to establish a deployment dependency.
// This ensures the Function App is fully provisioned before the subscription is created.
resource existingFunctionApp 'Microsoft.Web/sites@2024-04-01' existing = {
  name: functionAppResourceName
}

// Event Subscription targeting the Function App webhook endpoint.
// The Function App must expose an Event Grid trigger function at the
// /runtime/webhooks/EventGrid path (standard Azure Functions Event Grid binding).
// NOTE: On first deployment, the function code may not be deployed yet.
// Deploy infra first, then code, then re-run to activate the subscription.
resource eventSubscription 'Microsoft.EventGrid/topics/eventSubscriptions@2024-06-01-preview' = {
  parent: eventGridTopic
  name: 'evgs-portaljobs-${uniqueSuffix}'
  properties: {
    destination: {
      endpointType: 'WebHook'
      properties: {
        // Azure Functions Event Grid trigger endpoint convention.
        // Uses functionAppDefaultHostName param for the URL, and functionAppId
        // is consumed via existingFunctionApp to guarantee deployment ordering.
        #disable-next-line use-secure-value-for-secure-inputs // Webhook URL is not a secret; linter false positive
        endpointUrl: 'https://${functionAppDefaultHostName}/runtime/webhooks/EventGrid?functionName=JobEventHandler'
      }
    }
    filter: {
      // Accept all event types from our custom topic
      isSubjectCaseSensitive: false
    }
    eventDeliverySchema: 'EventGridSchema'
    retryPolicy: {
      maxDeliveryAttempts: 30
      eventTimeToLiveInMinutes: 1440
    }
    labels: [
      // Track the target Function App for operational reference
      existingFunctionApp.id
    ]
  }
}

@description('Resource ID of the Event Grid Custom Topic.')
output topicId string = eventGridTopic.id

@description('Endpoint URL for publishing events to the Custom Topic.')
output topicEndpoint string = eventGridTopic.properties.endpoint

@description('Access key for publishing events (primary key). Use with @secure() downstream.')
#disable-next-line outputs-should-not-contain-secrets // Key must flow to app settings; no Key Vault in dev topology
output topicKey string = eventGridTopic.listKeys().key1
