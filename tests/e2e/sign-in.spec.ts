import { expect, test, type Page } from '@playwright/test'

const password = process.env.E2E_DEMO_PASSWORD
if (!password) throw new Error('Set E2E_DEMO_PASSWORD to the password used when seeding.')

async function signIn(page: Page, userName: string, secret: string) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(userName)
  await page.getByLabel('Password').fill(secret)
  await page.keyboard.press('Enter')
}

const accounts = [
  { userName: 'requester@flowdesk.example', name: 'Riley Requester', roles: 'Requester' },
  { userName: 'manager@flowdesk.example', name: 'Morgan Manager', roles: 'Approver, Requester' },
  { userName: 'agent.it@flowdesk.example', name: 'Ash IT Agent', roles: 'Agent' },
  { userName: 'admin@flowdesk.example', name: 'Alex Admin', roles: 'Admin' },
]

for (const account of accounts) {
  test(`${account.name} can sign in and out`, async ({ page }) => {
    await signIn(page, account.userName, password)
    await expect(page.getByRole('heading', { name: `Welcome, ${account.name}` })).toBeVisible()
    await expect(page.getByText(account.roles, { exact: true })).toBeVisible()

    await page.reload()
    await expect(page.getByRole('heading', { name: `Welcome, ${account.name}` })).toBeVisible()

    await page.getByRole('button', { name: 'Sign out' }).click()
    await expect(page.getByRole('heading', { name: 'Sign in to FlowDesk' })).toBeVisible()
    await page.goto('/')
    await expect(page).toHaveURL(/\/login$/)
  })
}

test('a refused sign-in shows an error and allows another try', async ({ page }) => {
  await signIn(page, 'nobody@flowdesk.example', 'not-the-password')
  await expect(page.getByRole('alert')).toHaveText('The email or password is incorrect.')
  await expect(page.getByRole('button', { name: 'Sign in' })).toBeEnabled()
})
