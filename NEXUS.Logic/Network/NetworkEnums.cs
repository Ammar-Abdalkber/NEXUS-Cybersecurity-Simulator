namespace NEXUS.Network;

public enum NodeType
{
    CoreServer,
    DatabaseServer,
    Firewall,
    Router,
    Workstation,
    CloudNode,
    SecurityGateway,
    BackupServer,
    ExternalNetwork
}

public enum NodeState { Secure, Warning, Compromised, Isolated, Offline, Restoring }

public enum ConnectionStatus { Active, Disabled }

public enum ZoneType { External, Dmz, Internal }

public enum NodeAction { Scan, Isolate, Restore, ActivateFirewall, DisableFirewall, ViewDetails }

public static class NetworkLabels
{
    public static string TypeLabel(NodeType t) => t switch
    {
        NodeType.CoreServer => "CORE SERVER",
        NodeType.DatabaseServer => "DATABASE SERVER",
        NodeType.Firewall => "FIREWALL",
        NodeType.Router => "ROUTER",
        NodeType.Workstation => "WORKSTATION",
        NodeType.CloudNode => "CLOUD NODE",
        NodeType.SecurityGateway => "SECURITY GATEWAY",
        NodeType.BackupServer => "BACKUP SERVER",
        NodeType.ExternalNetwork => "EXTERNAL NETWORK",
        _ => t.ToString().ToUpperInvariant()
    };

    public static string StateLabel(NodeState s) => s.ToString().ToUpperInvariant();

    public static string ActionLabel(NodeAction a) => a switch
    {
        NodeAction.Scan => "SCAN NODE",
        NodeAction.Isolate => "ISOLATE NODE",
        NodeAction.Restore => "RESTORE NODE",
        NodeAction.ActivateFirewall => "ACTIVATE FIREWALL",
        NodeAction.DisableFirewall => "DISABLE FIREWALL",
        NodeAction.ViewDetails => "VIEW DETAILS",
        _ => a.ToString().ToUpperInvariant()
    };
}
