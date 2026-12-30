import AxeBuilder from '@axe-core/playwright'
import { expect, type Browser, type Page } from '@playwright/test'

export const password = process.env.E2E_DEMO_PASSWORD ?? ''
if (!password) throw new Error('Set E2E_DEMO_PASSWORD to the password used when seeding.')

export async function signIn(page: Page, userName: string, secret = password) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(`${userName}@flowdesk.example`)
  await page.getByLabel('Password').fill(secret)
  await page.keyboard.press('Enter')
}

/** Opens a separate browser session, so several people can take part in one test. */
export async function as(browser: Browser, userName: string, page?: Page): Promise<Page> {
  const viewport = page?.viewportSize()
  const context = await browser.newContext({ viewport })
  const session = await context.newPage()
  await signIn(session, userName)
  await expect(session.getByRole('heading', { name: /^Welcome/ })).toBeVisible()
  return session
}

export async function expectAccessible(page: Page) {
  const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze()
  expect(violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(', ')}`)).toEqual([])
}
