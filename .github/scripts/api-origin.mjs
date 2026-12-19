// Prints the API's origin, https://<apiHostName>, for the SPA build to use as VITE_API_BASE_URL.
// The host comes from infra/dmfitness.bicepparam, the same value the deployment gives the API's site
// and the SPA's Content-Security-Policy, so the SPA cannot be built for an API its browser would block.
//
// Usage: node .github/scripts/api-origin.mjs <bicepparam file>
//
// The file must hold exactly one line of the form param apiHostName = '<host>' (LF or CRLF line
// endings). On valid input it prints the origin and exits 0; on any invalid input it prints nothing on
// stdout, a one-line reason on stderr, and exits 1.
// Imports only Node built-ins, so it runs without npm ci.
import { readFileSync } from 'node:fs'
import process from 'node:process'

const apiHostNameLine = /^param apiHostName = '([A-Za-z0-9.-]+)'$/

function fail(reason) {
  console.error(`api-origin: ${reason}`)
  process.exit(1)
}

function readApiHostName(parameterFilePath) {
  let content
  try {
    content = readFileSync(parameterFilePath, 'utf8')
  } catch (error) {
    fail(`cannot read the parameter file ${JSON.stringify(parameterFilePath)} (${error.code ?? error.message})`)
  }

  const hostNames = content.split(/\r?\n/).flatMap((line) => {
    const match = apiHostNameLine.exec(line)
    return match ? [match[1]] : []
  })

  if (hostNames.length !== 1) {
    fail(
      `expected exactly one line "param apiHostName = '<host>'" in ${JSON.stringify(parameterFilePath)}, found ${hostNames.length}`,
    )
  }

  return hostNames[0]
}

const args = process.argv.slice(2)
if (args.length !== 1) {
  fail(`expected 1 argument (<bicepparam file>), got ${args.length}`)
}

console.log(`https://${readApiHostName(args[0])}`)
