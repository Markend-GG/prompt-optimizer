# Prompt Optimizer Windows

Windows tray app for optimizing prompts with OpenAI-compatible or Anthropic APIs.

## Features

- Tray resident WPF app
- Manual prompt optimization window
- Global hotkey optimization flow
- Settings for provider, base URL, API key, model, temperature, max tokens, hotkey, and notifications
- Local preset editor
- Local optimization history
- API key is stored with Windows DPAPI under the current user

## Build

```powershell
dotnet build .\PromptOptimizer.Windows\PromptOptimizer.Windows.csproj -c Release
```

## Privacy

The app sends selected text and rendered prompts to the provider configured by the user. It also stores local optimization history in `%APPDATA%\PromptOptimizer`. API keys are not stored in plaintext settings files.
