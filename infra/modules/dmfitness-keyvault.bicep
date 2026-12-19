// The DM Fitness Key Vault: the Data Protection key, the two secrets the template can derive, and
// the shared VM identity's two roles. The DM Auth client id and client secret are not created here:
// the operator seeds them after registering the client.

@description('Azure region of the Key Vault.')
param location string

@description('Name of the DM Fitness Key Vault.')
param keyVaultName string

@description('Name of the DM Fitness Application Insights resource whose connection string the vault stores.')
param appInsightsName string

@description('Principal id of the shared VM\'s system-assigned identity.')
param vmPrincipalId string

var keyVaultSecretsUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')
var keyVaultCryptoServiceEncryptionUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', 'e147488a-f6f5-4113-8e2d-b22465e65bf6')

resource appInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: appInsightsName
}

resource keyVault 'Microsoft.KeyVault/vaults@2024-11-01' = {
  name: keyVaultName
  location: location
  properties: {
    tenantId: tenant().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 90
  }
}

// Protects the API's ASP.NET Core Data Protection key ring (KeyVault:DataProtectionKeyId).
resource dataProtectionKey 'Microsoft.KeyVault/vaults/keys@2024-11-01' = {
  parent: keyVault
  name: 'dataprotection'
  properties: {
    kty: 'RSA'
    keySize: 2048
    keyOps: [
      'wrapKey'
      'unwrapKey'
    ]
  }
}

// Windows authentication to the local SQL Server Express instance: the value holds no password.
resource fitnessDbConnectionStringSecret 'Microsoft.KeyVault/vaults/secrets@2024-11-01' = {
  parent: keyVault
  name: 'ConnectionStrings--FitnessDb'
  properties: {
    value: 'Server=.\\SQLEXPRESS;Database=DMFitness;Trusted_Connection=True;TrustServerCertificate=True'
  }
}

resource azureMonitorConnectionStringSecret 'Microsoft.KeyVault/vaults/secrets@2024-11-01' = {
  parent: keyVault
  name: 'AzureMonitor--ConnectionString'
  properties: {
    value: appInsights.properties.ConnectionString
  }
}

resource vmSecretsUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, vmPrincipalId, keyVaultSecretsUserRoleId)
  scope: keyVault
  properties: {
    roleDefinitionId: keyVaultSecretsUserRoleId
    principalId: vmPrincipalId
    principalType: 'ServicePrincipal'
  }
}

resource vmCryptoServiceEncryptionUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(dataProtectionKey.id, vmPrincipalId, keyVaultCryptoServiceEncryptionUserRoleId)
  scope: dataProtectionKey
  properties: {
    roleDefinitionId: keyVaultCryptoServiceEncryptionUserRoleId
    principalId: vmPrincipalId
    principalType: 'ServicePrincipal'
  }
}

output keyVaultName string = keyVault.name
output keyVaultUri string = keyVault.properties.vaultUri
output dataProtectionKeyId string = dataProtectionKey.properties.keyUri
