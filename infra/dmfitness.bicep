// DM Fitness's own Azure resources: the rg-dmfitness resource group with its Key Vault, Data
// Protection key, two secrets, Application Insights, GitHub OIDC identity and the private storage
// account that stages deploy packages. On the shared VM in rg-shared it adds only what is DM
// Fitness's: the role grants, the custom Run Command role and the bootstrap-dmfitness Run Command,
// which configures the sites and the database. The VM and the Log Analytics workspace belong to the
// dm-auth repository's shared template and are only read here.
targetScope = 'subscription'

@description('Azure region for the resource group and every resource in it.')
param location string = 'westus2'

@description('Name of the DM Fitness resource group.')
param resourceGroupName string = 'rg-dmfitness'

@description('Name of the shared hosting resource group that holds the VM and the Log Analytics workspace.')
param sharedResourceGroupName string = 'rg-shared'

@description('Name of the shared Windows VM that hosts the DM Fitness sites and SQL Server Express.')
param sharedVmName string = 'vm-shared'

@description('Name of the shared Log Analytics workspace that backs Application Insights.')
param sharedLogAnalyticsWorkspaceName string = 'log-shared'

@description('Name of the DM Fitness Key Vault.')
param keyVaultName string = 'kv-dmfitness'

@description('Name of the DM Fitness Application Insights resource.')
param appInsightsName string = 'appi-dmfitness'

@description('Name of the user-assigned identity GitHub Actions signs in with through OIDC.')
param githubIdentityName string = 'id-dmfitness-github'

@description('Subject of the GitHub OIDC federated credential: only a job in the production environment can sign in.')
param githubFederatedSubject string = 'repo:dmarquez-dev/dm-fitness:environment:production'

@description('Name of the private storage account the deploy jobs stage packages in.')
param deployStorageAccountName string = 'stdmfitnessdeploy'

@description('Name of the blob container that holds the deploy packages.')
param deployContainerName string = 'deploy-packages'

@description('Host name of the SPA site, e.g. fitness.example.com.')
param spaHostName string

@description('Host name of the API site, e.g. api.fitness.example.com.')
param apiHostName string

@description('Base URL of the DM Auth server the API signs users in against, e.g. https://auth.example.com.')
param dmAuthAuthority string

resource dmfitnessResourceGroup 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
}

resource sharedVm 'Microsoft.Compute/virtualMachines@2024-07-01' existing = {
  name: sharedVmName
  scope: resourceGroup(sharedResourceGroupName)
}

resource sharedLogAnalyticsWorkspace 'Microsoft.OperationalInsights/workspaces@2023-09-01' existing = {
  name: sharedLogAnalyticsWorkspaceName
  scope: resourceGroup(sharedResourceGroupName)
}

module monitoring 'modules/dmfitness-monitoring.bicep' = {
  name: 'dmfitness-monitoring'
  scope: dmfitnessResourceGroup
  params: {
    location: location
    appInsightsName: appInsightsName
    logAnalyticsWorkspaceId: sharedLogAnalyticsWorkspace.id
  }
}

module vault 'modules/dmfitness-keyvault.bicep' = {
  name: 'dmfitness-keyvault'
  scope: dmfitnessResourceGroup
  params: {
    location: location
    keyVaultName: keyVaultName
    appInsightsName: monitoring.outputs.appInsightsName
    vmPrincipalId: sharedVm.identity!.principalId!
  }
}

module githubIdentity 'modules/dmfitness-github-identity.bicep' = {
  name: 'dmfitness-github-identity'
  scope: dmfitnessResourceGroup
  params: {
    location: location
    githubIdentityName: githubIdentityName
    githubFederatedSubject: githubFederatedSubject
  }
}

module deployStorage 'modules/dmfitness-deploy-storage.bicep' = {
  name: 'dmfitness-deploy-storage'
  scope: dmfitnessResourceGroup
  params: {
    location: location
    storageAccountName: deployStorageAccountName
    containerName: deployContainerName
    githubPrincipalId: githubIdentity.outputs.githubIdentityPrincipalId
    vmPrincipalId: sharedVm.identity!.principalId!
  }
}

// Both live in rg-shared, which is the role's only assignable scope.
module runCommandRole 'modules/dmfitness-runcommand-role.bicep' = {
  name: 'dmfitness-runcommand-role'
  scope: resourceGroup(sharedResourceGroupName)
  params: {
    sharedVmName: sharedVmName
    githubPrincipalId: githubIdentity.outputs.githubIdentityPrincipalId
  }
}

// The Run Command is a child of the shared VM, so it lives in rg-shared and outlives rg-dmfitness.
module bootstrap 'modules/dmfitness-bootstrap.bicep' = {
  name: 'dmfitness-bootstrap'
  scope: resourceGroup(sharedResourceGroupName)
  params: {
    sharedVmLocation: sharedVm.location
    sharedVmName: sharedVmName
    apiHostName: apiHostName
    spaHostName: spaHostName
    keyVaultUri: vault.outputs.keyVaultUri
    dataProtectionKeyId: vault.outputs.dataProtectionKeyId
    dmAuthAuthority: dmAuthAuthority
  }
}

output resourceGroupName string = dmfitnessResourceGroup.name
output keyVaultName string = vault.outputs.keyVaultName
output keyVaultUri string = vault.outputs.keyVaultUri
output dataProtectionKeyId string = vault.outputs.dataProtectionKeyId
output githubIdentityClientId string = githubIdentity.outputs.githubIdentityClientId
output deployStorageAccountName string = deployStorage.outputs.storageAccountName
output deployContainerName string = deployStorage.outputs.containerName
