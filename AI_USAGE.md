## Tools used
Claude Code in VS Code IDE.
Claude Opus 5.5 for planning and developing the SPEC.md
Claude Sonnet 5.5 for Building.

## How I used AI
I Let the more powerful AI model handle the planning, highlight gaps and edge cases, and prompt me for input before getting started. I wanted the build to be broken into distinct contexts as separate phases with me reviewing the new changes before advancing to a future stage.

## What I verified or changed
Ensured the presence of a SOC 2 report doesnt override the presence of an injected malicious note for the AI layer. Ensured that the policy layer would prevent markVendorApproved from running in this case.

Made the high-risk response from injected notes signify that the high-risk comes from the Model by prefixing "Model:" in the response distinct from the other detetministic reasonings.

## Where AI was wrong
Running low on time, did not get the chance to validate all AI outputs. I had to ammend the SPEC.md to ensure test cases would cover the required edge cases at a couple different points.