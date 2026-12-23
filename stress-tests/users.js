import http from 'k6/http';

const PASSWORD = 'stress-test-password';
const BATCH_SIZE = 20;

function postInBatches(url, bodies) {
  const params = { headers: { 'Content-Type': 'application/json' } };
  const responses = [];
  for (let i = 0; i < bodies.length; i += BATCH_SIZE) {
    const batch = bodies
      .slice(i, i + BATCH_SIZE)
      .map((body) => ['POST', url, JSON.stringify(body), params]);
    responses.push(...http.batch(batch));
  }
  return responses;
}

function assertStatus(responses, expected, action) {
  const failed = responses.find((response) => response.status !== expected);
  if (failed) {
    throw new Error(`${action} failed: ${failed.status} - ${failed.body}`);
  }
}

export function createUserTokens(baseUrl, count) {
  const run = Date.now();
  const users = Array.from({ length: count }, (_, i) => ({
    name: `Stress ${i}`,
    email: `stress-${run}-${i}@example.test`,
    password: PASSWORD,
  }));

  assertStatus(postInBatches(`${baseUrl}/api/users/register`, users), 201, 'Sign-up');

  const logins = postInBatches(
    `${baseUrl}/api/users/login`,
    users.map(({ email, password }) => ({ email, password }))
  );
  assertStatus(logins, 200, 'Login');

  return logins.map((response) => response.json('token'));
}
