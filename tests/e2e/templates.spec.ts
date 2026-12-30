import { randomUUID } from 'node:crypto'
import { expect, test } from '@playwright/test'
import { as, expectAccessible } from './helpers'

test('an admin creates, changes and deactivates a request type', async ({ browser, page: viewport }) => {
  const [admin, requester] = await Promise.all(['admin', 'requester'].map((name) => as(browser, name, viewport)))
  const name = `Parking permit ${randomUUID().slice(0, 8)}`

  await admin.goto('/templates/new')
  await admin.getByLabel('Name').fill(name)
  await admin.getByRole('group', { name: 'Field 1' }).getByLabel('Label').fill('Car registration')
  await admin.getByRole('button', { name: 'Add field' }).click()
  const second = admin.getByRole('group', { name: 'Field 2' })
  await second.getByLabel('Label').fill('Car park')
  await second.getByLabel('Type').selectOption('List of options')
  await second.getByLabel('Options, one per line').fill('North\nSouth')
  await admin.getByRole('button', { name: 'Move field 2 up' }).click()
  await admin.getByLabel('Step 1 approver').selectOption('HR Lead')
  await expectAccessible(admin)
  await admin.getByRole('button', { name: 'Create request type' }).click()
  await expect(admin.getByRole('listitem').filter({ hasText: name })).toContainText('Version 1. Due in 72 hours. Approved by HR Lead.')

  await requester.goto('/requests/new')
  await requester.getByLabel('What do you need?').selectOption(name)
  await expect(requester.getByLabel('Car park')).toContainText('North')
  await expect(requester.getByLabel('Car registration')).toBeVisible()

  await admin.getByRole('link', { name: `Edit ${name}` }).click()
  await admin.getByRole('button', { name: 'Add step' }).click()
  await admin.getByLabel('Step 2 approver').selectOption('Finance')
  await admin.getByRole('button', { name: 'Publish version 2' }).click()
  await expect(admin.getByRole('listitem').filter({ hasText: name })).toContainText('Version 2. Due in 72 hours. Approved by HR Lead, then Finance.')
  await expectAccessible(admin)

  await admin.getByRole('button', { name: `Deactivate ${name}` }).click()
  await expect(admin.getByRole('button', { name: `Activate ${name}`, exact: true })).toBeVisible()
  await requester.reload()
  await expect(requester.getByLabel('What do you need?')).not.toContainText(name)
})
