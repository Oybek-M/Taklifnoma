import * as fs from 'node:fs'
import * as path from 'node:path'
import { fileURLToPath } from 'node:url'
import * as z from 'zod'
import { invitationDocumentSchema } from '../src/schema/document.js'

const __filename = fileURLToPath(import.meta.url)
const __dirname = path.dirname(__filename)

export function generateInvitationDocumentJsonSchema(): Record<string, unknown> {
  const jsonSchema = z.toJSONSchema(invitationDocumentSchema, {
    target: 'draft-2020-12',
  })

  return {
    $id: 'urn:taklifnoma:invitation-document:v1',
    title: 'InvitationDocument',
    ...jsonSchema,
  }
}

const isMain = process.argv[1] === __filename
if (isMain) {
  const fullSchema = generateInvitationDocumentJsonSchema()
  const outDir = path.resolve(__dirname, '../schema')
  if (!fs.existsSync(outDir)) {
    fs.mkdirSync(outDir, { recursive: true })
  }

  const outFile = path.join(outDir, 'invitation-document.v1.schema.json')
  fs.writeFileSync(outFile, JSON.stringify(fullSchema, null, 2) + '\n', 'utf-8')
  console.log(`Exported JSON schema to ${outFile}`)
}
