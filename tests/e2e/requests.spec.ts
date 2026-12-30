import { expect, test, type Page } from '@playwright/test'
import { as, expectAccessible } from './helpers'

async function submitLaptopRequest(page: Page): Promise<string> {
  await page.getByRole('link', { name: 'New request' }).click()
  await page.getByLabel('What do you need?').selectOption('Laptop request')
  await page.getByLabel('Model').selectOption('Developer')
  await page.getByLabel('Business reason').fill('Current laptop cannot run the test suite.')
  await page.getByRole('button', { name: 'Submit for approval' }).click()
  const heading = page.getByRole('heading', { level: 1, name: /^Laptop request #\d+$/ })
  await expect(heading).toBeVisible()
  return (await heading.textContent())!
}

const status = (page: Page, text: string) => expect(page.getByRole('main').getByText(text, { exact: true }).first()).toBeVisible()

test('a laptop request goes from the employee to completion', async ({ browser, page: viewport }) => {
  test.slow()
  const [requester, manager, admin, agent] = await Promise.all(
    ['requester', 'manager', 'admin', 'agent.it'].map((name) => as(browser, name, viewport)),
  )

  const title = await submitLaptopRequest(requester)
  const path = new URL(requester.url()).pathname
  await status(requester, 'Submitted')
  await expectAccessible(requester)

  await manager.getByRole('link', { name: 'Go to approvals' }).click()
  await manager.getByRole('link', { name: title }).click()
  await manager.getByLabel(/^Comment/).fill('Approved for the new project')
  await expectAccessible(manager)
  await manager.getByRole('button', { name: 'Approve' }).click()
  await status(manager, 'Approved')
  await expect(manager.getByRole('button', { name: 'Approve' })).toHaveCount(0)

  await admin.getByRole('link', { name: 'Review and assign' }).click()
  await expectAccessible(admin)
  await admin.getByRole('link', { name: title }).click()
  await admin.getByLabel('Assign to').selectOption('Ash IT Agent')
  await admin.getByRole('button', { name: 'Assign' }).click()
  await expect(admin.getByLabel('Reassign to')).toBeVisible()

  await agent.getByRole('link', { name: 'Go to my work' }).click()
  await agent.getByRole('link', { name: title }).click()
  await agent.getByRole('button', { name: 'Start work' }).click()
  await status(agent, 'In progress')
  await agent.getByRole('button', { name: 'Mark as complete' }).click()
  await status(agent, 'Completed')

  await requester.goto('/notifications')
  await requester.getByRole('link', { name: `${title} is complete.` }).click()
  await expect(requester).toHaveURL(new RegExp(`${path}$`))
  await status(requester, 'Completed')
  const history = requester.getByRole('region', { name: 'History' }).getByRole('listitem')
  await expect(history).toHaveCount(7)
  await expect(history.last()).toContainText('Ash IT Agent completed the request')
  await expect(requester.getByText('“Approved for the new project”')).toBeVisible()
})

test('a rejection needs a reason, and the requester can read it', async ({ browser, page: viewport }) => {
  const [requester, manager] = await Promise.all(['requester', 'manager2'].map((name) => as(browser, name, viewport)))
  await submitLaptopRequest(requester)
  await manager.goto(new URL(requester.url()).pathname)

  await expect(manager.getByRole('button', { name: 'Reject' })).toBeVisible()
  await expect(manager.getByRole('link', { name: 'My requests' })).not.toHaveAttribute('aria-current')
  await manager.getByRole('button', { name: 'Reject' }).click()
  await expect(manager.getByText('Enter a reason for rejecting this request.')).toBeVisible()
  await manager.getByLabel(/^Comment/).fill('No budget this quarter')
  await manager.getByRole('button', { name: 'Reject' }).click()
  await status(manager, 'Rejected')

  await requester.reload()
  await expect(requester.getByText('“No budget this quarter”')).toBeVisible()
})

test('an incomplete draft can be saved, finished and then cancelled', async ({ browser, page: viewport }) => {
  const requester = await as(browser, 'requester2', viewport)
  await requester.getByRole('link', { name: 'New request' }).click()
  await requester.getByLabel('What do you need?').selectOption('Equipment purchase')
  await requester.getByLabel('Item').fill('Standing desk')
  await expectAccessible(requester)
  await requester.getByRole('button', { name: 'Save draft' }).click()
  await status(requester, 'Draft')

  await requester.getByRole('button', { name: 'Submit for approval' }).click()
  await expect(requester.getByText('Estimated cost is required.')).toBeVisible()

  await requester.getByRole('link', { name: 'Edit draft' }).click()
  await expect(requester.getByLabel('Item')).toHaveValue('Standing desk')
  await requester.getByLabel('Estimated cost').fill('450')
  await requester.getByRole('button', { name: 'Submit for approval' }).click()
  await status(requester, 'Submitted')

  requester.once('dialog', (dialog) => dialog.accept())
  await requester.getByRole('button', { name: 'Cancel request' }).click()
  await status(requester, 'Cancelled')
})

test('someone who opened a request earlier is told that it has changed', async ({ browser, page: viewport }) => {
  const [requester, first, second] = await Promise.all(['requester', 'manager', 'manager2'].map((name) => as(browser, name, viewport)))
  await submitLaptopRequest(requester)
  const path = new URL(requester.url()).pathname
  await Promise.all([first.goto(path), second.goto(path)])
  await expect(second.getByRole('button', { name: 'Approve' })).toBeVisible()

  await first.getByRole('button', { name: 'Approve' }).click()
  await status(first, 'Approved')
  await second.getByRole('button', { name: 'Approve' }).click()

  await expect(second.getByRole('alert')).toContainText('Someone else changed this request')
  await expect(second.getByRole('button', { name: 'Approve' })).toHaveCount(0)
})
