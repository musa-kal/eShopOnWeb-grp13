targetScope = 'subscription'

@minLength(1)
@maxLength(64)
@description('Name of the the environment which is used to generate a short unique hash used in all resources.')
param environmentName string

@minLength(1)
@description('Primary location for all resources')
param location string

// Optional parameters to override the default azd resource naming conventions. Update the main.parameters.json file to provide values. e.g.,:
// "resourceGroupName": {
//      "value": "myGroupName"
// }
param resourceGroupName string = ''
param webServiceName string = ''
param apiServiceName string = ''
param catalogDatabaseName string = 'catalogDatabase'
param catalogDatabaseServerName string = ''
param identityDatabaseName string = 'identityDatabase'
param identityDatabaseServerName string = ''
param appServicePlanName string = ''
param keyVaultName string = ''
param virtualNetworkName string = ''

@description('Keep false. Set true only for the first provisioning of an environment, so the SQL user-creation script can reach the servers, then redeploy with false.')
param sqlAllowAzureServices bool = false

@description('Id of the user or app to assign application roles')
param principalId string = ''

@secure()
@description('SQL Server administrator password')
param sqlAdminPassword string

@secure()
@description('Application user password')
param appUserPassword string

// Generated on each provision unless supplied; rotating it only invalidates outstanding API tokens
@secure()
@description('JWT signing key used to sign and validate API tokens (at least 32 bytes)')
param jwtSigningKey string = '${newGuid()}${newGuid()}'

// Seeded demo account passwords. Each needs upper, lower, digit and symbol.
@secure()
@minLength(8)
param demoUserPassword string

@secure()
@minLength(8)
param productManagerPassword string

@secure()
@minLength(8)
param adminPassword string

var abbrs = loadJsonContent('./abbreviations.json')
var resourceToken = toLower(uniqueString(subscription().id, environmentName, location))
var tags = { 'azd-env-name': environmentName }
var webName = !empty(webServiceName) ? webServiceName : '${abbrs.webSitesAppService}web-${resourceToken}'
var apiName = !empty(apiServiceName) ? apiServiceName : '${abbrs.webSitesAppService}api-${resourceToken}'
var webBaseUrl = 'https://${webName}.azurewebsites.net/'
var apiBaseUrl = 'https://${apiName}.azurewebsites.net/api/'
var vaultName = !empty(keyVaultName) ? keyVaultName : '${abbrs.keyVaultVaults}${resourceToken}'

// Organize resources in a resource group
resource rg 'Microsoft.Resources/resourceGroups@2021-04-01' = {
  name: !empty(resourceGroupName) ? resourceGroupName : '${abbrs.resourcesResourceGroups}${environmentName}'
  location: location
  tags: tags
}

// Network the apps use to reach the SQL servers
module vnet './core/networking/vnet.bicep' = {
  name: 'vnet'
  scope: rg
  params: {
    name: !empty(virtualNetworkName) ? virtualNetworkName : 'vnet-${resourceToken}'
    location: location
    tags: tags
  }
}

// The application frontend
module web './core/host/appservice.bicep' = {
  name: 'web'
  scope: rg
  params: {
    name: webName
    location: location
    appServicePlanId: appServicePlan.outputs.id
    keyVaultName: keyVault.outputs.name
    runtimeName: 'dotnetcore'
    runtimeVersion: '10.0'
    virtualNetworkSubnetId: vnet.outputs.appSubnetId
    tags: union(tags, { 'azd-service-name': 'web' })
    appSettings: {
      AZURE_SQL_CATALOG_CONNECTION_STRING_KEY: 'AZURE-SQL-CATALOG-CONNECTION-STRING'
      AZURE_SQL_IDENTITY_CONNECTION_STRING_KEY: 'AZURE-SQL-IDENTITY-CONNECTION-STRING'
      AZURE_KEY_VAULT_ENDPOINT: keyVault.outputs.endpoint
      baseUrls__apiBase: apiBaseUrl
      baseUrls__webBase: webBaseUrl
    }
  }
}

module webKeyVaultAccess './core/security/keyvault-access.bicep' = {
  name: 'web-keyvault-access'
  scope: rg
  params: {
    keyVaultName: keyVault.outputs.name
    principalId: web.outputs.identityPrincipalId
  }
}

// The public API
module api './core/host/appservice.bicep' = {
  name: 'api'
  scope: rg
  params: {
    name: apiName
    location: location
    appServicePlanId: appServicePlan.outputs.id
    keyVaultName: keyVault.outputs.name
    runtimeName: 'dotnetcore'
    runtimeVersion: '10.0'
    virtualNetworkSubnetId: vnet.outputs.appSubnetId
    tags: union(tags, { 'azd-service-name': 'api' })
    appSettings: {
      ConnectionStrings__CatalogConnection: '@Microsoft.KeyVault(VaultName=${vaultName};SecretName=AZURE-SQL-CATALOG-CONNECTION-STRING)'
      ConnectionStrings__IdentityConnection: '@Microsoft.KeyVault(VaultName=${vaultName};SecretName=AZURE-SQL-IDENTITY-CONNECTION-STRING)'
      Authentication__Jwt__SigningKey: '@Microsoft.KeyVault(VaultName=${vaultName};SecretName=Authentication--Jwt--SigningKey)'
      DemoUserPassword: '@Microsoft.KeyVault(VaultName=${vaultName};SecretName=DemoUserPassword)'
      ProductManagerPassword: '@Microsoft.KeyVault(VaultName=${vaultName};SecretName=ProductManagerPassword)'
      AdminPassword: '@Microsoft.KeyVault(VaultName=${vaultName};SecretName=AdminPassword)'
      baseUrls__apiBase: apiBaseUrl
      baseUrls__webBase: webBaseUrl
    }
  }
}

module apiKeyVaultAccess './core/security/keyvault-access.bicep' = {
  name: 'api-keyvault-access'
  scope: rg
  params: {
    keyVaultName: keyVault.outputs.name
    principalId: api.outputs.identityPrincipalId
  }
  dependsOn: [ webKeyVaultAccess ]
}

// The application database: Catalog
module catalogDb './core/database/sqlserver/sqlserver.bicep' = {
  name: 'sql-catalog'
  scope: rg
  params: {
    name: !empty(catalogDatabaseServerName) ? catalogDatabaseServerName : '${abbrs.sqlServers}catalog-${resourceToken}'
    databaseName: catalogDatabaseName
    location: location
    tags: tags
    sqlAdminPassword: sqlAdminPassword
    appUserPassword: appUserPassword
    keyVaultName: keyVault.outputs.name
    connectionStringKey: 'AZURE-SQL-CATALOG-CONNECTION-STRING'
    allowedSubnetId: vnet.outputs.appSubnetId
    allowAzureServices: sqlAllowAzureServices
  }
}

// The application database: Identity
module identityDb './core/database/sqlserver/sqlserver.bicep' = {
  name: 'sql-identity'
  scope: rg
  params: {
    name: !empty(identityDatabaseServerName) ? identityDatabaseServerName : '${abbrs.sqlServers}identity-${resourceToken}'
    databaseName: identityDatabaseName
    location: location
    tags: tags
    sqlAdminPassword: sqlAdminPassword
    appUserPassword: appUserPassword
    keyVaultName: keyVault.outputs.name
    connectionStringKey: 'AZURE-SQL-IDENTITY-CONNECTION-STRING'
    allowedSubnetId: vnet.outputs.appSubnetId
    allowAzureServices: sqlAllowAzureServices
  }
}

// Store secrets in a keyvault
module keyVault './core/security/keyvault.bicep' = {
  name: 'keyvault'
  scope: rg
  params: {
    name: vaultName
    location: location
    tags: tags
    principalId: principalId
  }
}

// Exposed to the apps as configuration key Authentication:Jwt:SigningKey by the Key Vault configuration provider
module jwtSigningKeySecret './core/security/keyvault-secret.bicep' = {
  name: 'jwt-signing-key'
  scope: rg
  params: {
    keyVaultName: keyVault.outputs.name
    name: 'Authentication--Jwt--SigningKey'
    secretValue: jwtSigningKey
  }
}

module demoUserPasswordSecret './core/security/keyvault-secret.bicep' = {
  name: 'demo-user-password'
  scope: rg
  params: {
    keyVaultName: keyVault.outputs.name
    name: 'DemoUserPassword'
    secretValue: demoUserPassword
  }
}

module productManagerPasswordSecret './core/security/keyvault-secret.bicep' = {
  name: 'product-manager-password'
  scope: rg
  params: {
    keyVaultName: keyVault.outputs.name
    name: 'ProductManagerPassword'
    secretValue: productManagerPassword
  }
}

module adminPasswordSecret './core/security/keyvault-secret.bicep' = {
  name: 'admin-password'
  scope: rg
  params: {
    keyVaultName: keyVault.outputs.name
    name: 'AdminPassword'
    secretValue: adminPassword
  }
}

// Create an App Service Plan to group applications under the same payment plan and SKU
module appServicePlan './core/host/appserviceplan.bicep' = {
  name: 'appserviceplan'
  scope: rg
  params: {
    name: !empty(appServicePlanName) ? appServicePlanName : '${abbrs.webServerFarms}${resourceToken}'
    location: location
    tags: tags
    sku: {
      name: 'B1'
    }
  }
}

// Data outputs
output AZURE_SQL_CATALOG_CONNECTION_STRING_KEY string = catalogDb.outputs.connectionStringKey
output AZURE_SQL_IDENTITY_CONNECTION_STRING_KEY string = identityDb.outputs.connectionStringKey
output AZURE_SQL_CATALOG_DATABASE_NAME string = catalogDb.outputs.databaseName
output AZURE_SQL_IDENTITY_DATABASE_NAME string = identityDb.outputs.databaseName

// App outputs
output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = tenant().tenantId
output AZURE_KEY_VAULT_ENDPOINT string = keyVault.outputs.endpoint
output AZURE_KEY_VAULT_NAME string = keyVault.outputs.name
output WEB_URI string = web.outputs.uri
output API_URI string = api.outputs.uri

output BLAZOR_API_BASE string = apiBaseUrl
output BLAZOR_WEB_BASE string = webBaseUrl
