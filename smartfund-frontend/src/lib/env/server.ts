import { z } from "zod";

const serverEnvSchema = z.object({
  NEXTAUTH_URL: z.string().url(),
  NEXTAUTH_SECRET: z.string().min(16),
  NEXT_PUBLIC_AUTH_AUTHORITY: z.string().url(),
  INTERNAL_AUTH_AUTHORITY: z.string().url().optional(),
  NEXT_PUBLIC_CLIENT_ID: z.string().min(1),
  AUTH_CLIENT_SECRET: z.string().min(1),
  AUTH_ACCEPT_SELF_SIGNED_CERTS: z
    .enum(["true", "false"])
    .optional()
    .default("false"),
  NEXT_PUBLIC_API_URL: z.string().url(),
  INTERNAL_API_URL: z.string().url().optional(),
});

type ServerEnv = z.infer<typeof serverEnvSchema>;

let cachedEnv: ServerEnv | null = null;

export function getServerEnv(): ServerEnv {
  if (cachedEnv) {
    return cachedEnv;
  }

  const parsed = serverEnvSchema.safeParse(process.env);
  if (!parsed.success) {
    throw new Error(
      `Invalid environment variables: ${JSON.stringify(parsed.error.flatten().fieldErrors)}`,
    );
  }

  cachedEnv = parsed.data;
  return cachedEnv;
}
