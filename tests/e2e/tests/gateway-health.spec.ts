import { expect, test } from '@playwright/test';

test('gateway health is healthy when the stack is running', async ({ request }) => {
  let response;
  try {
    response = await request.get('/health', {
      failOnStatusCode: false,
      timeout: 3_000,
    });
  } catch {
    test.skip(true, 'Gateway is not running; start the stack to execute this smoke test.');
    return;
  }

  expect(response.ok(), await response.text()).toBeTruthy();
});
