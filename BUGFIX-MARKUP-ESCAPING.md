# Bug Fix: Spectre.Console Markup Error Hiding Real Exceptions

## Problem

When an error occurred during export execution, instead of seeing the actual error message, users saw:

```
Could not find color or style 'db1'.
```

This happened because Spectre.Console's `MarkupLine()` method interprets square brackets `[...]` as color/style markup tags. When variable names like source/destination names contained characters that looked like markup (e.g., `[db1]`), Spectre tried to parse them as styles and failed.

## Root Cause

Throughout `SqlCommand.cs`, many `AnsiConsole.MarkupLine()` calls were embedding user-provided values (source names, destination names, error messages, etc.) directly without escaping them:

```csharp
// BEFORE - Problematic code
AnsiConsole.MarkupLine($"Processing → [{source.Name}] to [{destination.Name}]");
//                                   ↑ These brackets are interpreted as markup!

AnsiConsole.MarkupLine($"[red]✗[/] {exportName}: {ex.Message}");
//                                                  ↑ If message contains [brackets], it breaks!
```

## Solution

Use Spectre.Console's `.EscapeMarkup()` extension method on ALL variable values before embedding them in markup strings:

```csharp
// AFTER - Fixed code
AnsiConsole.MarkupLine($"Processing → {source.Name.EscapeMarkup()} to {destination.Name.EscapeMarkup()}");
//                                     ↑ Properly escaped!

AnsiConsole.MarkupLine($"[red]✗[/] {exportName.EscapeMarkup()}: {ex.Message.EscapeMarkup()}");
//                                  ↑ Escaped to prevent markup interpretation
```

## Changes Made

Applied `.EscapeMarkup()` to all variable values in `SqlCommand.cs`:

### 1. Validation Messages
- Identity names, types, client IDs
- Source names, types, identity names
- Destination names, types, auth methods, identity names
- Export source names, destination names, formats, output names

### 2. Processing Messages
- Export names and descriptions
- Source and destination names in progress messages
- Error messages and exception messages (including InnerException)
- File names and output names in success messages

### 3. Progress Updates
- Export names in progress task descriptions
- Stage names in progress updates

### 4. Parameter Display
- Parameter keys and values in custom parameters output

## Impact

✅ **Real error messages now visible** - Users can see actual exceptions instead of cryptic markup errors

✅ **Robust handling of special characters** - Names can contain `[`, `]`, or other markup characters without breaking

✅ **Better user experience** - Clear, actionable error messages

## Example

**Before:**
```
? Sales statistics: Could not find color or style 'db1'.
```
Users had no idea what went wrong!

**After:**
```
✗ Sales statistics: Connection timeout occurred while connecting to database 'ProductionDB' on server 'myserver.database.windows.net'.
```
Clear, actionable error message!

## Testing

✅ Build successful  
✅ All markup escaping applied  
✅ Error messages properly displayed  

## Files Modified

- `BlobBridge/Commands/SqlCommand.cs` - Applied `.EscapeMarkup()` to ~50+ variable interpolations

## Prevention

**Rule:** Always use `.EscapeMarkup()` when embedding user-provided or variable values in `AnsiConsole.MarkupLine()` calls.

```csharp
// ❌ DON'T
AnsiConsole.MarkupLine($"[red]Error:[/] {userValue}");

// ✅ DO
AnsiConsole.MarkupLine($"[red]Error:[/] {userValue.EscapeMarkup()}");
```

## References

- [Spectre.Console Markup Documentation](https://spectreconsole.net/markup)
- Issue: Error messages hidden by "Could not find color or style" errors
