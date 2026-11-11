namespace LinkRouter.Core.Domain.Rules;

/// <summary>
/// One rule, e.g. <c>host(github.com) and path(/my-org/*) -&gt; "Google Chrome"</c>:
/// if <see cref="When"/> matches a link, <see cref="Action"/> decides what is
/// pre-selected (ADR-0021). Made by <see cref="RuleParser"/>, applied by
/// <see cref="RuleEvaluator"/>.
/// </summary>
public sealed record Rule(Condition When, RuleAction Action);

// ---- The condition: a syntax tree of plain records ----

/// <summary>A node of a rule's condition, the part before <c>-&gt;</c>.</summary>
public abstract record Condition;

/// <summary><c>host(pattern)</c>: the link's host matches the pattern (<see cref="GlobPattern"/>).</summary>
public sealed record HostIs(string Pattern) : Condition;

/// <summary><c>path(pattern)</c>: the link's path matches the pattern (<see cref="GlobPattern"/>).</summary>
public sealed record PathIs(string Pattern) : Condition;

/// <summary><c>left and right</c></summary>
public sealed record And(Condition Left, Condition Right) : Condition;

/// <summary><c>left or right</c></summary>
public sealed record Or(Condition Left, Condition Right) : Condition;

/// <summary><c>not operand</c></summary>
public sealed record Not(Condition Operand) : Condition;

// ---- The action: the part after "->" ----

/// <summary>What a matching rule does.</summary>
public abstract record RuleAction;

/// <summary><c>-&gt; "Browser name"</c>: pre-select the configured browser with this display name.</summary>
public sealed record PreselectBrowser(string BrowserName) : RuleAction;

/// <summary><c>-&gt; exclude</c>: pre-select nothing, whatever the learned preference says.</summary>
public sealed record Exclude() : RuleAction;
