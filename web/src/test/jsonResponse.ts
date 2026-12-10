export const jsonResponse = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status })
