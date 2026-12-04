import { ModRegistrar } from 'cs2/modding'

async function validateExportTypes() {
  // only default export is processed by the UI, any named exports will be ignored.
  const isIndexFileValid: { default: ModRegistrar } =
    await import('../src/index')
  return isIndexFileValid
}
