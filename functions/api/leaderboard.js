const CORS_HEADERS = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "GET, OPTIONS",
  "Access-Control-Allow-Headers": "Content-Type",
  "Content-Type": "application/json; charset=utf-8",
  "Cache-Control": "public, max-age=15",
};

function getPeriodKey(period) {
  const now = new Date();
  if (period === "day") {
    const yyyy = now.getUTCFullYear();
    const mm = String(now.getUTCMonth() + 1).padStart(2, "0");
    const dd = String(now.getUTCDate()).padStart(2, "0");
    return `lb:day:${yyyy}-${mm}-${dd}`;
  }
  if (period === "week") {
    const d = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate()));
    const dayNum = d.getUTCDay() || 7;
    d.setUTCDate(d.getUTCDate() + 4 - dayNum);
    const yearStart = new Date(Date.UTC(d.getUTCFullYear(), 0, 1));
    const weekNo = Math.ceil(((d - yearStart) / 86400000 + 1) / 7);
    return `lb:week:${d.getUTCFullYear()}-W${String(weekNo).padStart(2, "0")}`;
  }
  return "lb:all";
}

export async function onRequestOptions() {
  return new Response(null, { status: 204, headers: CORS_HEADERS });
}

export async function onRequestGet(context) {
  const { request, env } = context;
  const url = new URL(request.url);
  const period = url.searchParams.get("period") || "all";
  const pseudo = (url.searchParams.get("pseudo") || "").trim().toLowerCase();

  if (!env.LEADERBOARD_KV) {
    return new Response(
      JSON.stringify({ ok: true, period, top: [], playerRank: -1, note: "KV not bound (local fallback)" }),
      { status: 200, headers: CORS_HEADERS }
    );
  }

  const key = getPeriodKey(period);
  let list = [];
  try {
    const data = await env.LEADERBOARD_KV.get(key, { type: "json" });
    if (Array.isArray(data)) list = data;
  } catch (_) {}

  const top50 = list.slice(0, 50).map((item, idx) => ({
    rank: idx + 1,
    pseudo: item.pseudo,
    score: item.score,
    distance: item.distance,
  }));

  let playerRank = -1;
  let playerEntry = null;
  if (pseudo) {
    const found = list.findIndex((e) => e.pseudo.toLowerCase() === pseudo);
    if (found >= 0) {
      playerRank = found + 1;
      playerEntry = { rank: playerRank, ...list[found] };
    }
  }

  return new Response(
    JSON.stringify({ ok: true, period, total: list.length, top: top50, playerRank, playerEntry }),
    { status: 200, headers: CORS_HEADERS }
  );
}
