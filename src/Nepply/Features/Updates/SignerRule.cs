using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Nepply.Modules.Updates;

/// <summary>
/// Approved update publisher: the leaf's exact CN and optional O (null for individual
/// validation certificates that omit O), issued directly by a CA whose public key is pinned.
/// Leaf certificates rotate (renewals, short-lived cloud certificates), so they are never
/// pinned themselves. Pinning the issuer's key survives CA reissue and cross-signed chains.
/// </summary>
internal sealed record SignerRule(string CommonName, string? Organization, IReadOnlyList<string> IssuerSpkiSha256)
{
    private const string CommonNameOid = "2.5.4.3", OrganizationOid = "2.5.4.10";

    internal bool IsWellFormed => !string.IsNullOrWhiteSpace(CommonName)
        && (Organization is null || !string.IsNullOrWhiteSpace(Organization))
        && IssuerSpkiSha256.Count > 0 && IssuerSpkiSha256.All(pin => pin.Length == 64 && pin.All(char.IsAsciiHexDigit));

    internal bool Matches(X509Certificate2 leaf, X509Certificate2 issuer)
    {
        // The provider chain must really pair this leaf with its immediate issuer.
        if (!leaf.IssuerName.RawData.AsSpan().SequenceEqual(issuer.SubjectName.RawData)) return false;
        if (!TryReadSingleAttribute(leaf.SubjectName, CommonNameOid, out string? cn) || cn != CommonName) return false;
        if (!TryReadSingleAttribute(leaf.SubjectName, OrganizationOid, out string? org) || org != Organization) return false;
        string pin = SpkiSha256(issuer);
        return IssuerSpkiSha256.Any(approved => string.Equals(approved, pin, StringComparison.OrdinalIgnoreCase));
    }

    internal static string SpkiSha256(X509Certificate2 certificate) =>
        Convert.ToHexString(SHA256.HashData(certificate.PublicKey.ExportSubjectPublicKeyInfo()));

    // False when repeated or when any RDN is multi-valued: ambiguous subjects never match,
    // including against an individual rule where Organization is null.
    private static bool TryReadSingleAttribute(X500DistinguishedName name, string oid, out string? value)
    {
        value = null;
        foreach (var rdn in name.EnumerateRelativeDistinguishedNames())
        {
            if (rdn.HasMultipleElements) { value = null; return false; }
            if (rdn.GetSingleElementType().Value != oid) continue;
            if (value != null) { value = null; return false; }
            value = rdn.GetSingleElementValue();
        }
        return true;
    }
}
