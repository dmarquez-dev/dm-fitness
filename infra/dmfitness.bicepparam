// Parameters for dmfitness.bicep. Holds no secret: every value here is public, and every parameter
// left out takes the template's default. The pipeline reads apiHostName from this file to build the
// SPA, so keep that line as it is: one line, single quotes, nothing after the value.
using 'dmfitness.bicep'

param spaHostName = 'dmfitness.dev'
param apiHostName = 'api.dmfitness.dev'
param dmAuthAuthority = 'https://api.auth.dmauth.dev'
