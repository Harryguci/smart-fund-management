"use client";

import { useSession } from "next-auth/react";
import { useRouter } from "next/navigation";
import { Button } from "@sfms/ui-components";
import { LogOut } from "lucide-react";
import { ThemeToggle } from "@/components/theme-toggle";

export function Header() {
  const { data: session } = useSession();
  const router = useRouter();

  return (
    <header className="flex h-14 lg:h-[60px] items-center gap-4 border-b bg-gray-100/40 px-6 dark:bg-gray-800/40">
      <div className="flex flex-1 items-center gap-4">
        <h1 className="font-semibold text-lg">Compliance Dashboard</h1>
      </div>
      <div className="flex items-center gap-4">
        <span className="text-sm text-gray-500 dark:text-gray-400">
          {session?.user?.name || session?.user?.email}
        </span>
        <ThemeToggle />
        <Button
          variant="ghost"
          size="sm"
          className="gap-2"
          onClick={() => router.push("/auth/signout")}
        >
          <LogOut className="h-4 w-4" />
          Sign Out
        </Button>
      </div>
    </header>
  );
}
