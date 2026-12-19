const MAX_ENTRIES = 500;
const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type",
  "Content-Type": "application/json; charset=utf-8",
};

function getPeriodKeys(now = new Date()) {
  const yyyy = now.getUTCFullYear();
  const mm = String(now.getUTCMonth() + 1).padStart(2, "0");
  const dd = String(now.getUTCDate()).padStart(2, "0");
  const dayKey = `lb:day:${yyyy}-${mm}-${dd}`;

  // ISO week number
  const d = new Date(Date.UTC(yyyy, now.getUTCMonth(), now.getUTCDate()));
  const dayNum = d.getUTCDay() || 7;
  d.setUTCDate(d.getUTCDate() + 4 - dayNum);
  const yearStart = new Date(Date.UTC(d.getUTCFullYear(), 0, 1));
  const weekNo = Math.ceil(((d - yearStart) / 86400000 + 1) / 7);
  const weekKey = `lb:week:${d.getUTCFullYear()}-W${String(weekNo).padStart(2, "0")}`;

  return { all: "lb:all", week: weekKey, day: dayKey };
}

function sanitizePseudo(raw) {
  if (typeof raw !== "string") return "";
  const cleaned = raw.trim().replace(/[^\p{L}\p{N}_\-\s]/gu, "").slice(0, 20);
  return cleaned;
}

async function upsertLeaderboard(kv, key, entry, ttlSeconds) {
  let list = [];
  try {
    const existing = await kv.get(key, { type: "json" });
    if (Array.isArray(existing)) list = existing;
  } catch (_) {}

  const idx = list.findIndex((e) => e.pseudo.toLowerCase() === entry.pseudo.toLowerCase());
  if (idx >= 0) {
    if (entry.score > list[idx].score) {
      list[idx] = entry;
    }
  } else {
    list.push(entry);
  }

  list.sort((a, b) => b.score - a.score || b.distance - a.distance);
  if (list.length > MAX_ENTRIES) list = list.slice(0, MAX_ENTRIES);

  const opts = ttlSeconds ? { expirationTtl: ttlSeconds } : undefined;
  await kv.put(key, JSON.stringify(list), opts);
  const rank = list.findIndex((e) => e.pseudo.toLowerCase() === entry.pseudo.toLowerCase()) + 1;
  return rank;
}

export async function onRequestOptions() {
  return new Response(null, { status: 204, headers: CORS_HEADERS });
}

export async function onRequestPost(context) {
  const { request, env } = context;
  if (!env.LEADERBOARD_KV) {
    return new Response(JSON.stringify({ ok: false, error: "KV namespace LEADERBOARD_KV not bound" }), {
      status: 503,
      headers: CORS_HEADERS,
    });
  }

  let body;
  try {
    body = await request.json();
  } catch {
    return new Response(JSON.stringify({ ok: false, error: "Invalid JSON body" }), {
      status: 400,
      headers: CORS_HEADERS,
    });
  }

  const pseudo = sanitizePseudo(body.pseudo);
  const score = Number(body.score);
  const distance = Number(body.distance);

  if (!pseudo || pseudo.length < 2) {
    return new Response(JSON.stringify({ ok: false, error: "Pseudo must be 2-20 characters" }), {
      status: 400,
      headers: CORS_HEADERS,
    });
  }
  if (!Number.isFinite(score) || score < 0 || score > 99999999) {
    return new Response(JSON.stringify({ ok: false, error: "Invalid score" }), {
      status: 400,
      headers: CORS_HEADERS,
    });
  }
  if (!Number.isFinite(distance) || distance < 0 || distance > 9999999) {
    return new Response(JSON.stringify({ ok: false, error: "Invalid distance" }), {
      status: 400,
      headers: CORS_HEADERS,
    });
  }

  const entry = {
    pseudo,
    score: Math.floor(score),
    distance: Math.floor(distance),
    updatedAt: new Date().toISOString(),
  };

  const keys = getPeriodKeys();
  const [rankAll, rankWeek, rankDay] = await Promise.all([
    upsertLeaderboard(env.LEADERBOARD_KV, keys.all, entry, null),
    upsertLeaderboard(env.LEADERBOARD_KV, keys.week, entry, 60 * 60 * 24 * 14),
    upsertLeaderboard(env.LEADERBOARD_KV, keys.day, entry, 60 * 60 * 48),
  ]);

  return new Response(
    JSON.stringify({ ok: true, entry, ranks: { all: rankAll, week: rankWeek, day: rankDay } }),
    { status: 200, headers: CORS_HEADERS }
  );
}
