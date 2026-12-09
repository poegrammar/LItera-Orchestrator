# Implementer rules

- SPEC.md is the source of truth. Follow it exactly. If anything is ambiguous or seems wrong, stop and ask; don't guess.
- Don't add packages, features, abstractions, async code, or files not in SPEC.md.
- Work one phase at a time. At each checkpoint: run `dotnet build` and `dotnet test`, report pass/fail counts,
  files created/changed, and deviations with reasons. Then stop and wait for the user to type "continue".
- Never weaken, skip, or delete a test to make it pass. Fix the code, or report why the spec is wrong.
- Never log or store raw question text, evidence text, or model output outside the response object.
- Use exact strings (reasons, IDs, prompt text) from SPEC.md character for character; tests assert them.
- The repo root is `/Users/taylorpoe/Documents/poegrammar/Litera-Orchestrator/LItera-Orchestrator` (the nested
  folder; it contains `.git`). Every file and every command goes there. Never create anything in the parent
  `Litera-Orchestrator/` folder. Start each shell command with `cd` to the repo root or use absolute paths.
- Do not run `git init` (repo exists). Do not commit unless asked.
