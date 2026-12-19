# BlazorAI — .NET 10 RAG Application with Tool Calling

A Retrieval-Augmented Generation (RAG) web application built with **C# / .NET 10 and Blazor**, using **Azure AI Search** for document indexing/retrieval, **OpenAI** for embeddings, chat, and tool calling (weather lookups), and **Docker** for deployment on **Render**.

**Live Demo:** [https://rag-net.onrender.com/](https://rag-net.onrender.com/)

## Key Features

- **RAG Pipeline:** Retrieves relevant context from Azure AI Search and grounds answers with citation lookups from `BlazorAI/markdown-files`.
- **Tool Calling:** Invokes external tools (such as weather information) when a prompt requires live data.
- **Access Control:** Cookie-based authentication gate protecting paid API tokens, plus `/login` and `/logout` flows configured via environment variables.
- **Containerized Deployment:** Multi-stage `Dockerfile` targeting .NET 10 SDK and ASP.NET Core runtime images.

## Architecture Overview

1. **Document Ingestion & Chunking (Azure Cloud):** Upload and chunk source documents in Azure AI Search (`rag-documents` index).
2. **Embeddings & Generation (OpenAI):** Generates query embeddings (`IEmbeddingGenerator`) and answers prompts with tool-calling support.
3. **Citation Resolution:** `MarkdownRepository` reads referenced Markdown files from `markdown-files` relative to `ContentRootPath`.
4. **Web UI & Auth (Blazor / ASP.NET Core):** Locks routes behind cookie auth and serves the app on port `8080` in production.

## Project Structure

```text
BlazorAI.slnx
├── Dockerfile
├── .dockerignore
├── README.md
└── BlazorAI/
    ├── Program.cs
    ├── Tools.cs
    ├── Components/
    ├── Services/
    ├── markdown-files/
    └── appsettings.json