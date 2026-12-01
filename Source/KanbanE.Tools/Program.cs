using KanbanE.Tools.Lizenzen;

if (args is ["lizenzen", ..])
{
    return await Lizenzbefehl.AusfuehrenAsync(args[1..]);
}

return Microsoft.Playwright.Program.Main(args);
