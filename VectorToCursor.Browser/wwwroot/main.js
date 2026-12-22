import { dotnet } from './_framework/dotnet.js'

const dotnetRuntime = await dotnet
  .withDiagnosticTracing(false)
  .withApplicationArgumentsFromQuery()
  .create();

// Browsers throw when local storage is turned off; the app then works with its default settings.
dotnetRuntime.setModuleImports('settings-storage', {
  getItem: key => {
    try {
      return globalThis.localStorage.getItem(key);
    } catch {
      return null;
    }
  },
  setItem: (key, value) => {
    try {
      globalThis.localStorage.setItem(key, value);
    } catch {
    }
  },
});

dotnetRuntime.setModuleImports('browser-features', {
  hasFolderPicker: () => 'showDirectoryPicker' in globalThis,
});

const config = dotnetRuntime.getConfig();

await dotnetRuntime.runMain(config.mainAssemblyName, [globalThis.location.href]);
