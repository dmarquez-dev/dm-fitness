// The bootstrap-dmfitness Run Command on the shared VM: configures the DM Fitness app pools, sites,
// API settings, SPA web.config and database. Deployed into the shared resource group. No parameter
// carries a secret. A Run Command takes the VM's own region, which can differ from the region of
// rg-dmfitness. The caller reads it from the VM and passes it in, because Bicep requires a
// resource's location to be known when the deployment starts, which an existing resource's is not
// (BCP120).

@description('Azure region of the shared VM, read from the VM resource by the caller.')
param sharedVmLocation string

@description('Name of the shared Windows VM.')
param sharedVmName string

@description('Host name of the API site.')
param apiHostName string

@description('Host name of the SPA site.')
param spaHostName string

@description('URI of the DM Fitness Key Vault.')
param keyVaultUri string

@description('Versionless identifier of the Data Protection key.')
param dataProtectionKeyId string

@description('Base URL of the DM Auth server the API signs users in against.')
param dmAuthAuthority string

resource sharedVm 'Microsoft.Compute/virtualMachines@2024-07-01' existing = {
  name: sharedVmName
}

resource bootstrapRunCommand 'Microsoft.Compute/virtualMachines/runCommands@2024-07-01' = {
  parent: sharedVm
  name: 'bootstrap-dmfitness'
  location: sharedVmLocation
  properties: {
    source: {
      script: loadTextContent('../scripts/bootstrap-dmfitness.ps1')
    }
    parameters: [
      {
        name: 'ApiHostName'
        value: apiHostName
      }
      {
        name: 'SpaHostName'
        value: spaHostName
      }
      {
        name: 'KeyVaultUri'
        value: keyVaultUri
      }
      {
        name: 'DataProtectionKeyId'
        value: dataProtectionKeyId
      }
      {
        name: 'DmAuthAuthority'
        value: dmAuthAuthority
      }
      {
        name: 'SpaWebConfigBase64'
        value: loadFileAsBase64('../iis/dmfitness-spa.web.config')
      }
    ]
    treatFailureAsDeploymentFailure: true
    asyncExecution: false
  }
}
