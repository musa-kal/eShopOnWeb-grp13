param name string
param location string = resourceGroup().location
param tags object = {}

param addressPrefix string = '10.0.0.0/16'
param appSubnetPrefix string = '10.0.1.0/24'

// One subnet for App Service regional VNet integration. Its Microsoft.Sql service endpoint lets the
// SQL servers admit this subnet by a virtual network rule instead of the allow-all-Azure firewall rule.
resource vnet 'Microsoft.Network/virtualNetworks@2023-05-01' = {
  name: name
  location: location
  tags: tags
  properties: {
    addressSpace: {
      addressPrefixes: [ addressPrefix ]
    }
    subnets: [
      {
        name: 'app'
        properties: {
          addressPrefix: appSubnetPrefix
          serviceEndpoints: [
            { service: 'Microsoft.Sql' }
          ]
          delegations: [
            {
              name: 'app-service'
              properties: { serviceName: 'Microsoft.Web/serverFarms' }
            }
          ]
        }
      }
    ]
  }
}

output appSubnetId string = vnet.properties.subnets[0].id
