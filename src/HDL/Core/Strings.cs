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

        // Displays
        public static string DisplaysHeader => T("Connected displays", "Telas conectadas agora");
        public static string Refresh => T("↻ Refresh", "↻ Atualizar");
        public static string ColDisplay => T("Display", "Tela");
        public static string ColConnector => T("Connection", "Conexão");
        public static string ColResolution => T("Resolution", "Resolução");
        public static string ColStatus => "Status";
        public static string StatusPrimary => T("★ primary", "★ principal");
        public static string StatusDisconnected => T("not connected", "desconectada");
        public static string DisplaysHint => T(
            "Check the displays that should open Hydra in Big Picture. Grey ones are saved but not connected now.",
            "Marque as telas que devem abrir o Hydra em Big Picture. As cinzas estão salvas, mas desconectadas agora.");
        public static string Forget => T("Forget", "Esquecer");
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
        public static string RuleGroup => T("Rule", "Regra");
        public static string RulePrimary => T("Primary display is checked", "Tela principal é marcada");
        public static string RuleAny => T("Any checked display is active", "Qualquer tela marcada ativa");
        public static string RuleOnly => T("Only checked displays are active", "Só telas marcadas ativas");
        public static string RulePrimaryTip => T(
            "TV and monitor both on: the display Windows chose as primary decides.",
            "TV e monitor ligados ao mesmo tempo: vale a tela que o Windows escolheu como principal.");
        public static string RuleAnyTip => T(
            "Big Picture whenever a checked display is on (TV alone or mirrored).",
            "Big Picture sempre que uma tela marcada estiver ligada (TV sozinha ou espelhada).");
        public static string RuleOnlyTip => T(
            "Big Picture only when every active display is checked. Avoids false positives with the TV as a second screen.",
            "Big Picture só quando todas as telas ativas são marcadas. Evita falso positivo com a TV como 2ª tela.");

        // Options
        public static string DesktopModeLabel => T("On the monitor, open Hydra:", "No monitor, abrir Hydra:");
        public static string DesktopTray => T("In the tray (hidden)", "Na bandeja (oculto)");
        public static string DesktopTaskbar => T("Minimized to the taskbar", "Minimizado na barra de tarefas");
        public static string DesktopNone => T("Don't open it", "Não abrir");
        public static string WaitLabel => T("Wait for the TV up to:", "Esperar a TV por até:");
        public static string Seconds => "s";
        public static string HydraLabel => "Hydra:";
        public static string Browse => T("Browse…", "Procurar…");
        public static string HydraNotFound => T("(not found — click Browse…)", "(não encontrado — clique em Procurar…)");
        public static string ExeFilter => T("Hydra|Hydra.exe|Programs|*.exe", "Hydra|Hydra.exe|Programas|*.exe");

        // Autostart
        public static string HydraAutostartWarning => T(
            "⚠ Hydra is set to start by itself. This stops HDL from working.",
            "⚠ O Hydra está configurado para iniciar sozinho. Isso impede o HDL de funcionar.");
        public static string DisableHydraAutostart => T("Disable Hydra autostart", "Desativar autostart do Hydra");
        public static string HydraAutostartDisabled => T(
            "Done. Also turn off the option to start Hydra with the system in Hydra's settings, or Hydra adds it back.",
            "Pronto. Desligue também, nas configurações do Hydra, a opção de iniciar com o sistema, senão ele recria a entrada.");
        public static string HydraTip => T(
            "Tip: keep Hydra's own \"start in Big Picture\" option off — HDL decides that.",
            "Dica: deixe desligada a opção do Hydra de iniciar em Big Picture — quem decide é o HDL.");
        public static string StartWithWindows => T("Start with Windows", "Iniciar com o Windows");
        public static string DisabledInTaskManager => T(
            "It is turned off in Task Manager; saving turns it back on.",
            "Está desativado no Gerenciador de Tarefas; salvar reativa.");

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

        // Preview & actions
        public static string PreviewPrefix => T("Right now it would be:", "Agora seria:");
        public static string ModeBigPicture => "BIG PICTURE";
        public static string ModeDesktop => T("DESKTOP", "ÁREA DE TRABALHO");
        public static string TestNow => T("Test now", "Testar agora");
        public static string Testing => T("Testing…", "Testando…");
        public static string OpenLog => T("Open log", "Abrir log");
        public static string Uninstall => T("Uninstall", "Desinstalar");
        public static string Save => T("Save", "Salvar");
        public static string Saved => T("Saved ✓", "Salvo ✓");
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
