import { describe, expect, it } from "vitest";
import { formatChatbotDisplayText } from "@/lib/format-chatbot-display-text";

describe("formatChatbotDisplayText", () => {
  it("replaces RAG with Chatbot", () => {
    expect(formatChatbotDisplayText("Trợ lý AI Tài chính (RAG)")).toBe(
      "Trợ lý AI Tài chính (Chatbot)",
    );
  });

  it("replaces Financial RAG and service name", () => {
    expect(formatChatbotDisplayText("Financial RAG stack")).toBe(
      "Financial Chatbot stack",
    );
    expect(formatChatbotDisplayText("FinancialRAGService")).toBe(
      "Financial Chatbot",
    );
  });
});
