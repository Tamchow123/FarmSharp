// Rejected even at tier 2: lambdas and System.Linq are the Lambdas & LINQ unlock.

List<int> counts = [1, 2, 3];
var big = counts.Where(count => count > 1).Count();

Log($"{big}");
