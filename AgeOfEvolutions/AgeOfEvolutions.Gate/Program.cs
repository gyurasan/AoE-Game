using AgeOfEvolutions.Gate;

var options = GateOptions.FromEnvironment(Environment.GetEnvironmentVariable);
GateApp.Build(options, new Accounts(options.DataFile)).Run();