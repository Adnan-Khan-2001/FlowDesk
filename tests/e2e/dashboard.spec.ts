import { expect, test, type Page } from '@playwright/test'
import { expectAccessible, signIn } from './helpers'

const day = (offset: number) => new Date(Date.now() + offset * 86_400_000).toISOString().slice(0, 10)

/** Other tests create requests today, so this range holds only the seeded samples. */
async function openSampleDates(page: Page) {
  await expect(page.getByRole('heading', { name: /^Welcome/ })).toBeVisible()
  await page.getByRole('link', { name: 'Dashboard' }).click()
  await page.getByLabel('Created from (UTC)').fill(day(-60))
  await page.getByLabel('Created to (UTC)').fill(day(-1))
}

const tile = (page: Page, label: string) =>
  page.getByRole('main').locator('dl > div').filter({ has: page.getByText(label, { exact: true }) }).locator('dd').first()

test('an admin sees totals and can open the requests behind them', async ({ page }) => {
  await signIn(page, 'admin')
  await openSampleDates(page)

  await expect(tile(page, 'All requests')).toHaveText('30')
  await expect(tile(page, 'Open')).toHaveText('15')
  await expect(tile(page, 'Overdue')).toHaveText('7')
  await expect(tile(page, 'Median time to complete')).toHaveText(/hours|days/)
  await expectAccessible(page)

  await page.getByRole('row', { name: /^Completed 8/ }).getByRole('link').click()
  await expect(page.getByRole('heading', { name: 'All requests' })).toBeVisible()
  await expect(page.getByText('8 requests', { exact: true })).toBeVisible()
  await expect(page.getByLabel('Status')).toHaveValue('Completed')
  await expect(page.getByLabel('Created to (UTC)')).toHaveValue(day(-1))

  await page.goBack()
  await page.getByRole('link', { name: 'Employment letter' }).click()
  await expect(page.getByText('8 requests', { exact: true })).toBeVisible()

  await page.goBack()
  await tile(page, 'Overdue').getByRole('link').click()
  await expect(page.getByText('7 requests', { exact: true })).toBeVisible()
})

test('a requester sees figures for their own requests only', async ({ page }) => {
  await signIn(page, 'requester')
  await openSampleDates(page)

  await expect(page.getByText('These figures count only the requests you can see.')).toBeVisible()
  await expect(tile(page, 'All requests')).toHaveText('13')
  await expect(page.getByRole('table', { name: 'Requests by status' }).getByRole('link')).toHaveCount(0)
})
