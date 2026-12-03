@description('Azure region for the Durable Task Scheduler resource.')
param location string = resourceGroup().location

@description('Base name of the Durable Task Scheduler resource.')
param schedulerName string

@description('Name of the Durable Task Hub.')
param taskHubName string

@allowed([
  'Consumption'
  'Dedicated'
])
@description('SKU name for the Durable Task Scheduler.')
param skuName string = 'Consumption'

@description('Principal ID of the identity granted Durable Task Data Contributor access.')
param principalId string

@allowed([
  'User'
  'ServicePrincipal'
])
@description('Principal type of the identity granted Durable Task Data Contributor access.')
param principalType string = 'ServicePrincipal'

@description('Allowed IP CIDR ranges for the Durable Task Scheduler.')
param ipAllowlist array = [
  '0.0.0.0/0'
]

var durableTaskDataContributorRoleId = subscriptionResourceId(
  'Microsoft.Authorization/roleDefinitions',
  '0ad04412-c4d5-4796-b79c-f76d14c8d402'
)

resource scheduler 'Microsoft.DurableTask/schedulers@2025-11-01' = {
  name: '${schedulerName}-${uniqueString(resourceGroup().id, schedulerName)}'
  location: location
  properties: {
    sku: {
      name: skuName
    }
    ipAllowlist: ipAllowlist
  }

  resource taskHub 'taskHubs@2025-11-01' = {
    name: taskHubName
  }
}

resource schedulerRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(scheduler.id, principalId, durableTaskDataContributorRoleId)
  scope: scheduler
  properties: {
    principalId: principalId
    principalType: principalType
    roleDefinitionId: durableTaskDataContributorRoleId
  }
}

output endpoint string = scheduler.properties.endpoint
output connectionString string = 'Endpoint=${scheduler.properties.endpoint};Authentication=DefaultAzure'
output taskHubName string = scheduler::taskHub.name
