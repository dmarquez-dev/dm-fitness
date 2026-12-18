// The user-assigned identity GitHub Actions signs in with through OIDC, and its federated
// credential. Its role grants are made where their scopes live, in dmfitness-deploy-storage.bicep
// and dmfitness-runcommand-role.bicep, from the principal id this module outputs.

@description('Azure region of the identity.')
param location string

@description('Name of the user-assigned identity GitHub Actions signs in with through OIDC.')
param githubIdentityName string

@description('Subject of the GitHub OIDC federated credential.')
param githubFederatedSubject string

resource githubIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: githubIdentityName
  location: location
}

resource githubMainCredential 'Microsoft.ManagedIdentity/userAssignedIdentities/federatedIdentityCredentials@2023-01-31' = {
  parent: githubIdentity
  name: 'github-main'
  properties: {
    issuer: 'https://token.actions.githubusercontent.com'
    audiences: [
      'api://AzureADTokenExchange'
    ]
    subject: githubFederatedSubject
  }
}

output githubIdentityClientId string = githubIdentity.properties.clientId
output githubIdentityPrincipalId string = githubIdentity.properties.principalId
