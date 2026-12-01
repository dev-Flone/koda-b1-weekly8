import { apiRequest } from "./api";

export const createTransfer = (request, accessToken) => {
  return apiRequest("/transfer", {
    method: "POST",
    accessToken,
    headers: {
      "Idempotency-Key": crypto.randomUUID(),
    },
    body: JSON.stringify(request),
  });
};
