using BlazeUI.Cli;

// BlazeUI CLI entry point.
//
// Intentionally dependency-free: raw argument parsing keeps the tool fast to
// start, trivially AOT-friendly, and buildable offline. When the command set
// grows, this can be swapped for System.CommandLine without changing the
// command contracts below.

return CommandRouter.Run(args);
