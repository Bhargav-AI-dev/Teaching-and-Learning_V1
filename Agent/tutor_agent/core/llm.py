"""The LLM behind `decide`: an OpenAI model deployed in Microsoft Foundry.

Settings come from Agent/.env (see .env.example):
    FOUNDRY_BASE_URL   e.g. https://<resource>.openai.azure.com/openai/v1/   (OpenAI-compatible v1 endpoint)
    FOUNDRY_API_KEY
    FOUNDRY_MODEL      the deployment name
    FOUNDRY_API_VERSION  only for the older Azure endpoint style (https://<resource>.openai.azure.com/);
                         leave empty for the v1 endpoint.
"""

from __future__ import annotations

import os


class LlmNotConfigured(RuntimeError):
    pass


def make_chat():
    base = os.getenv("FOUNDRY_BASE_URL", "").strip()
    key = os.getenv("FOUNDRY_API_KEY", "").strip()
    model = os.getenv("FOUNDRY_MODEL", "").strip()
    version = os.getenv("FOUNDRY_API_VERSION", "").strip()
    if not (base and key and model):
        raise LlmNotConfigured("Set FOUNDRY_BASE_URL, FOUNDRY_API_KEY and FOUNDRY_MODEL in Agent/.env (or use --no-llm).")
    if version:
        from langchain_openai import AzureChatOpenAI
        return AzureChatOpenAI(azure_endpoint=base, api_key=key, azure_deployment=model, api_version=version, timeout=120, max_retries=2)
    from langchain_openai import ChatOpenAI
    return ChatOpenAI(base_url=base, api_key=key, model=model, timeout=120, max_retries=2)


def make_decide_fn():
    """decide_fn(module, messages) -> the module's decision; one structured-output runnable per module."""
    chat = make_chat()
    runnables = {}

    def decide(module, messages):
        if module.key not in runnables:
            runnables[module.key] = chat.with_structured_output(module.decision_model)
        return runnables[module.key].invoke(messages)

    return decide
