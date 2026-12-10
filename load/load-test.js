import http from 'k6/http';
import exec from 'k6/execution';
import { sleep } from 'k6';
import { Counter, Trend } from 'k6/metrics';

const BASE_URL = 'http://api:8080';
const SCENARIO = __ENV.SCENARIO;
const KEY_PREFIX = __ENV.KEY_PREFIX;

// Account ids come from database/bulk-data.sql.
const HOT_ACCOUNT = 2;
const FIRST_OTHER_ACCOUNT = 3;
const LAST_ACCOUNT = 2000;
const LAST_SEEDED_TRANSACTION = 1000000;
const MORE_THAN_ANY_BALANCE = 999999;

const STATUSES = [200, 201, 409, 422, 500];
const COUNTERS = ['new_201', 'new_422', 'replay_ok', 'replay_mismatch', 'retried_after_409', 'status_other'];
const counters = {};
for (const name of [...COUNTERS, ...STATUSES.map((status) => `status_${status}`)]) {
    counters[name] = new Counter(name);
}
const readTime = new Trend('read_ms', true);
const writeTime = new Trend('write_ms', true);

export const options = {
    vus: Number(__ENV.VUS),
    duration: __ENV.DURATION,
    summaryTrendStats: ['p(50)', 'p(95)', 'p(99)', 'max'],
};

export default function () {
    if (SCENARIO === 'mixed') {
        mixed();
    } else {
        hotAccount();
    }
}

export function handleSummary(data) {
    return { stdout: `SUMMARY ${JSON.stringify(data.metrics)}\n` };
}

function mixed() {
    const roll = Math.random() * 100;
    const account = otherAccount();

    if (roll < 20) {
        write(`/api/accounts/${account}/deposit`, { amount: amount() });
    } else if (roll < 35) {
        const tooMuch = Math.random() < 0.05;
        write(`/api/accounts/${account}/withdraw`, { amount: tooMuch ? MORE_THAN_ANY_BALANCE : amount() });
    } else if (roll < 60) {
        write('/api/transfers', transfer(account, otherAccount(account)));
    } else if (roll < 80) {
        read(`/api/accounts/${account}`, 'account');
    } else if (roll < 95) {
        read(`/api/accounts/${account}/transactions`, 'history');
    } else {
        read(`/api/transactions/${randomInt(1, LAST_SEEDED_TRANSACTION)}`, 'transaction');
    }
}

// Every request writes to the same account; transfers go both ways with a random other account.
function hotAccount() {
    const roll = Math.random() * 100;

    if (roll < 33) {
        write(`/api/accounts/${HOT_ACCOUNT}/deposit`, { amount: amount() });
    } else if (roll < 58) {
        write(`/api/accounts/${HOT_ACCOUNT}/withdraw`, { amount: amount() });
    } else if (roll < 79) {
        write('/api/transfers', transfer(HOT_ACCOUNT, otherAccount()));
    } else {
        write('/api/transfers', transfer(otherAccount(), HOT_ACCOUNT));
    }
}

function read(path, name) {
    const response = http.get(BASE_URL + path, params(name));
    readTime.add(response.timings.duration);
    countStatus(response);
}

function write(path, body) {
    const key = `${KEY_PREFIX}-${exec.vu.idInTest}-${exec.vu.iterationInScenario}`;
    let response = send(path, body, key);

    // Only the lock scenario retries: it shows that a request rejected with 409 succeeds later with the same key.
    for (let attempt = 0; SCENARIO === 'locked' && response.status === 409 && attempt < 5; attempt++) {
        sleep(1);
        counters.retried_after_409.add(1);
        response = send(path, body, key);
    }

    if (response.status !== 201 && response.status !== 422) {
        return;
    }

    // The first stored answer for a key is the only one that adds a database row.
    counters[`new_${response.status}`].add(1);

    if (SCENARIO === 'mixed' && Math.random() < 0.03) {
        const replay = send(path, body, key);
        const same = replay.status === response.status && storedId(replay) === storedId(response);
        counters[same ? 'replay_ok' : 'replay_mismatch'].add(1);
    }
}

function send(path, body, key) {
    const request = params('write');
    request.headers['Content-Type'] = 'application/json';
    request.headers['Idempotency-Key'] = key;

    const response = http.post(BASE_URL + path, JSON.stringify(body), request);
    writeTime.add(response.timings.duration);
    countStatus(response);
    return response;
}

function storedId(response) {
    return response.status === 201 ? response.json('id') : response.json('transactionId');
}

function params(name) {
    return { headers: { Authorization: `Bearer ${__ENV.TOKEN}` }, tags: { name } };
}

function countStatus(response) {
    const counter = STATUSES.includes(response.status) ? `status_${response.status}` : 'status_other';
    counters[counter].add(1);
}

function transfer(sourceAccountId, targetAccountId) {
    return { sourceAccountId, targetAccountId, amount: amount() };
}

function otherAccount(except) {
    let account = randomInt(FIRST_OTHER_ACCOUNT, LAST_ACCOUNT);
    while (account === except) {
        account = randomInt(FIRST_OTHER_ACCOUNT, LAST_ACCOUNT);
    }
    return account;
}

function amount() {
    return randomInt(100, 50000) / 100;
}

function randomInt(min, max) {
    return min + Math.floor(Math.random() * (max - min + 1));
}
