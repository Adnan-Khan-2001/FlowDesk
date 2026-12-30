import { expect, test } from '@playwright/test'
import { expectAccessible, signIn } from './helpers'

const accounts = [
  { userName: 'requester', name: 'Riley Requester', menu: ['Home', 'Dashboard', 'My requests'] },
  { userName: 'manager', name: 'Morgan Manager', menu: ['Home', 'Dashboard', 'My requests', 'Approvals'] },
  { userName: 'agent.it', name: 'Ash IT Agent', menu: ['Home', 'Dashboard', 'My work'] },
  { userName: 'admin', name: 'Alex Admin', menu: ['Home', 'Dashboard', 'All requests', 'Request types'] },
]

for (const account of accounts) {
  test(`${account.name} signs in, sees only their own menu, and signs out`, async ({ page }) => {
    await signIn(page, account.userName)
    await expect(page.getByRole('heading', { name: `Welcome, ${account.name}` })).toBeVisible()
    await expect(page.getByRole('navigation', { name: 'Main' }).getByRole('link')).toHaveText(account.menu)
    await expectAccessible(page)

    await page.reload()
    await expect(page.getByRole('heading', { name: `Welcome, ${account.name}` })).toBeVisible()

    await page.getByRole('button', { name: 'Sign out' }).click()
    await expect(page.getByRole('heading', { name: 'Sign in to FlowDesk' })).toBeVisible()
    await page.goto('/')
    await expect(page).toHaveURL(/\/login$/)
  })
}

test('a refused sign-in shows an error and allows another try', async ({ page }) => {
  await signIn(page, 'nobody', 'not-the-password')
  await expect(page.getByRole('alert')).toHaveText('The email or password is incorrect.')
  await expect(page.getByRole('button', { name: 'Sign in' })).toBeEnabled()
  await expectAccessible(page)
})

test("pages for other roles are not available, even by address", async ({ page }) => {
  await signIn(page, 'requester')
  await expect(page.getByRole('heading', { name: /^Welcome/ })).toBeVisible()
  for (const path of ['/inbox', '/queue', '/all', '/templates']) {
    await page.goto(path)
    await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible()
  }
})
