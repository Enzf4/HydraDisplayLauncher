using System.Globalization;

namespace HDL.Core
{
    /// <summary>
    /// UI and log texts in English and Brazilian Portuguese. Kept in code instead of .resx so the
    /// app stays a single exe (.resx translations would ship as a pt-BR\ satellite folder).
    /// </summary>
    internal static class Strings
    {
        public static bool Portuguese { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";

        private static string T(string en, string pt) => Portuguese ? pt : en;

        public static string AppTitle => "Hydra Display Launcher";

        // Status card
        public static string StatusWouldOpen => T("If Windows started now, Hydra would open", "Se o Windows iniciasse agora, o Hydra abriria");
        public static string StatusWouldNot => T("If Windows started now, Hydra", "Se o Windows iniciasse agora, o Hydra");
        public static string StatusBigPicture => T("In Big Picture", "Em Big Picture");
        public static string StatusTray => T("In the tray", "Na bandeja");
        public static string StatusTaskbar => T("Minimized", "Minimizado");
        public static string StatusClosed => T("Would not open", "Não abriria");

        // Displays
        public static string DisplaysHeader => T("Displays", "Telas");
        public static string DisplaysHint => T(
            "Check the ones that should open Hydra in Big Picture",
            "Marque as que devem abrir o Hydra em Big Picture");
        public static string StatusPrimary => T("Primary", "Principal");
        public static string StatusConnected => T("connected", "conectada");
        public static string StatusDisconnected => T("not connected", "desconectada");
        public static string NoDisplays => T("No display found.", "Nenhuma tela encontrada.");
        public static string Forget => T("Forget", "Esquecer");
        public static string ForgetTip => T("Remove this display from the list", "Remover esta tela da lista");
        public static string IdenticalDisplays => T(
            "Two identical displays are told apart by their port: re-check them if you change cables.",
            "Duas telas idênticas são diferenciadas pela porta: confira de novo se trocar os cabos.");

        public static string Connector(string token)
        {
            switch (token)
            {
                case "Internal": return T("Internal", "Interno");
                case "Wireless": return T("Wireless", "Sem fio");
                case "Other": case null: return T("Other", "Outro");
                default: return token;
            }
        }

        // Rule
        public static string RuleGroup => T("When to open in Big Picture", "Quando abrir em Big Picture");
        public static string RulePrimary => T("When a checked TV is the primary display", "Quando uma TV marcada for a tela principal");
        public static string RuleAny => T("Whenever a checked TV is on", "Sempre que uma TV marcada estiver ligada");
        public static string RuleOnly => T("Only when every active display is checked", "Só quando todas as telas ligadas forem marcadas");
        public static string RulePrimaryTip => T(
            "With TV and monitor both on, the display Windows chose as primary decides.",
            "Com TV e monitor ligados, vale a tela que o Windows escolheu como principal.");
        public static string RuleAnyTip => T(
            "Also when the TV is mirrored or a second screen.",
            "Vale também com a TV espelhada ou como segunda tela.");
        public static string RuleOnlyTip => T(
            "Avoids Big Picture with the TV as the monitor's second screen.",
            "Evita Big Picture com a TV como segunda tela do monitor.");

        // Behavior
        public static string BehaviorHeader => T("Behavior", "Comportamento");
        public static string DesktopModeLabel => T("On the monitor, open Hydra", "No monitor, abrir o Hydra");
        public static string DesktopModeHint => T("When the decision is the desktop", "Quando a decisão for área de trabalho");
        public static string DesktopTray => T("In the tray (hidden)", "Na bandeja (oculto)");
        public static string DesktopTaskbar => T("Minimized to the taskbar", "Minimizado na barra de tarefas");
        public static string DesktopNone => T("Don't open it", "Não abrir");
        public static string WaitLabel => T("Wait for the TV", "Esperar a TV ligar");
        public static string WaitHint => T("Longest wait after logon for the TV to show up", "Tempo máximo após o login para a TV aparecer");
        public static string Seconds => T("seconds", "segundos");
        public static string HydraLabel => "Hydra";
        public static string Browse => T("Change…", "Alterar…");
        public static string HydraNotFound => T("Not found. Click Change… to choose Hydra.exe.", "Não encontrado. Clique em Alterar… para escolher o Hydra.exe.");
        public static string ExeFilter => T("Hydra|Hydra.exe|Programs|*.exe", "Hydra|Hydra.exe|Programas|*.exe");
        public static string StartWithWindows => T("Start with Windows", "Iniciar com o Windows");
        public static string StartupHint => T("Without it, HDL does nothing at logon", "Sem isso, o HDL não age no login");
        public static string On => T("On", "Ativado");
        public static string Off => T("Off", "Desativado");
        public static string DisabledInTaskManager => T(
            "It is turned off in Task Manager; saving turns it back on.",
            "Está desativado no Gerenciador de Tarefas; salvar reativa.");
        public static string HydraTip => T(
            "Keep Hydra's own \"start in Big Picture\" option off. HDL decides that.",
            "Deixe desligada a opção do Hydra de iniciar em Big Picture. Quem decide é o HDL.");

        // Hydra autostart conflict
        public static string HydraAutostartTitle => T("Hydra is set to start by itself.", "O Hydra está configurado para iniciar sozinho.");
        public static string HydraAutostartText => T("This stops HDL from working.", "Isso impede o HDL de funcionar.");
        public static string DisableHydraAutostart => T("Disable Hydra autostart", "Desativar autostart do Hydra");
        public static string HydraAutostartDisabled => T(
            "Done. Also turn off the option to start Hydra with the system in Hydra's settings, or Hydra adds it back.",
            "Pronto. Desligue também, nas configurações do Hydra, a opção de iniciar com o sistema, senão ele recria a entrada.");

        // Install screen
        public static string InstallIntro => T(
            "At Windows logon, HDL opens Hydra in Big Picture on the TV and in the tray on the monitor. Install it to choose your TV and the other settings.",
            "No login do Windows, o HDL abre o Hydra em Big Picture na TV e na bandeja no monitor. Instale para escolher a TV e as demais configurações.");
        public static string InstallNote => T(
            "Installs to {0} for this user only, adds a Start Menu shortcut and starts with Windows. No admin rights needed.",
            "Instala em {0} só para este usuário, cria um atalho no Menu Iniciar e inicia com o Windows. Não precisa de administrador.");
        public static string InstallUpdateNote => T(
            "HDL is already installed in {0}. Updating replaces the program and keeps your settings.",
            "O HDL já está instalado em {0}. Atualizar substitui o programa e mantém as configurações.");
        public static string Install => T("Install", "Instalar");
        public static string Update => T("Update", "Atualizar");
        public static string Cancel => T("Cancel", "Cancelar");
        public static string InstallInUse => T(
            "Could not copy HDL. If the installed copy is open, close it and try again.",
            "Não foi possível copiar o HDL. Se a cópia instalada estiver aberta, feche-a e tente de novo.");

        // Updates
        public static string CheckUpdatesLabel => T("Check for updates", "Procurar atualizações");
        public static string CheckUpdatesHint => T("When this window opens, asks GitHub for a newer version", "Ao abrir esta janela, consulta o GitHub por uma versão nova");
        public static string UpdateAvailableTitle => T("Version {0} is available.", "A versão {0} está disponível.");
        public static string UpdateAvailableText => T("You have {0}. Updating keeps your settings.", "Você está na {0}. Atualizar mantém as configurações.");
        public static string WhatsNew => T("What's new", "Novidades");
        public static string Updating => T("Updating…", "Atualizando…");
        public static string AskSaveBeforeUpdate => T("Save your changes before updating?", "Salvar as alterações antes de atualizar?");
        public static string UpdateFailed => T(
            "The update did not finish: {0}.\n\nHDL was not changed. Open the release page to download it by hand?",
            "A atualização não terminou: {0}.\n\nO HDL não foi alterado. Abrir a página da versão para baixar manualmente?");
        public static string UpdateErrDownload => T("could not download the files", "não foi possível baixar os arquivos");
        public static string UpdateErrChecksum => T("the download does not match the published checksum", "o download não confere com o checksum publicado");
        public static string UpdateErrContent => T("the zip does not hold HDL {0}", "o zip não contém o HDL {0}");
        public static string UpdateErrReplace => T("could not replace HDL.exe", "não foi possível substituir o HDL.exe");

        // Actions
        public static string ModeBigPicture => "Big Picture";
        public static string ModeDesktop => T("desktop", "área de trabalho");
        public static string TestNow => T("Test now", "Testar agora");
        public static string Testing => T("Testing…", "Testando…");
        public static string TestDone => T("Test done: {0} ✓", "Teste concluído: {0} ✓");
        public static string TestFailed => T("Test failed (code {0}). See the log.", "O teste falhou (código {0}). Veja o log.");
        public static string OpenLog => T("Open log", "Abrir log");
        public static string Uninstall => T("Uninstall…", "Desinstalar…");
        public static string Save => T("Save", "Salvar");
        public static string Saved => T("Saved ✓", "Salvo ✓");
        public static string Unsaved => T("Unsaved changes", "Alterações não salvas");
        public static string NoLogYet => T("There is no log yet.", "Ainda não há log.");
        public static string ChooseHydraFirst => T("Choose Hydra.exe first.", "Escolha o Hydra.exe primeiro.");
        public static string AskSave => T("Save your changes?", "Salvar as alterações?");
        public static string ConfirmUninstall => T(
            "Remove HDL, its settings, its log and its autostart entry?",
            "Remover o HDL, suas configurações, o log e a inicialização automática?");
        public static string AskRestoreHydra => T(
            "Turn Hydra's own autostart back on, as it was before HDL?",
            "Reativar a inicialização automática do próprio Hydra, como era antes do HDL?");
        public static string Uninstalled => T("HDL was removed.", "O HDL foi removido.");
        public static string ErrorPrefix => T("Something went wrong:", "Algo deu errado:");

        // Decision reasons (also written to the log)
        public static string ReasonNoDisplay => T("no active display", "nenhuma tela ativa");
        public static string ReasonPrimaryMarked => T("primary = {0}, checked for Big Picture", "principal = {0}, marcada como Big Picture");
        public static string ReasonPrimaryNotMarked => T("primary = {0}, not checked", "principal = {0}, não marcada");
        public static string ReasonActiveMarked => T("{0} is active and checked", "{0} está ativa e marcada");
        public static string ReasonNoMarkedActive => T("no checked display is active", "nenhuma tela marcada está ativa");
        public static string ReasonAllMarked => T("all active displays are checked", "todas as telas ativas estão marcadas");
        public static string ReasonActiveNotMarked => T("{0} is active and not checked", "{0} está ativa e não marcada");

        public static string Usage => T(
            "Usage: HDL.exe [--startup | --dry-run | --list-displays | --force bigpicture|desktop]",
            "Uso: HDL.exe [--startup | --dry-run | --list-displays | --force bigpicture|desktop]");
    }
}
