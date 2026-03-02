import { z } from "zod";

const clientEnvSchema = z.object({
  NEXT_PUBLIC_AUTH_AUTHORITY: z.string().url(),
  NEXT_PUBLIC_CLIENT_ID: z.string().min(1),
  NEXT_PUBLIC_API_URL: z.string().url(),
});

export type ClientEnv = z.infer<typeof clientEnvSchema>;

let cachedClientEnv: ClientEnv | null = null;

export function getClientEnv(): ClientEnv {
  if (cachedClientEnv) {
    return cachedClientEnv;
  }

  const parsed = clientEnvSchema.safeParse({
    NEXT_PUBLIC_AUTH_AUTHORITY: process.env.NEXT_PUBLIC_AUTH_AUTHORITY,
    NEXT_PUBLIC_CLIENT_ID: process.env.NEXT_PUBLIC_CLIENT_ID,
    NEXT_PUBLIC_API_URL: process.env.NEXT_PUBLIC_API_URL,
  });

  if (!parsed.success) {
    throw new Error(
      `Invalid public environment variables: ${JSON.stringify(parsed.error.flatten().fieldErrors)}`,
    );
  }

  cachedClientEnv = parsed.data;
  return cachedClientEnv;
}
