using System.Text;
using Beauty.Api;

var secret = Encoding.ASCII.GetBytes("12345678901234567890");
var time = DateTimeOffset.FromUnixTimeSeconds(59);
if (AdminTotp.MatchStep(secret, "287082", time) != 1)
    throw new Exception("RFC 6238 TOTP vector failed.");
if (AdminTotp.MatchStep(secret, "287083", time) is not null)
    throw new Exception("Incorrect TOTP code was accepted.");
if (AdminTotp.Base32(Encoding.ASCII.GetBytes("foo")) != "MZXW6")
    throw new Exception("Base32 encoding failed.");
var recovery = AdminTotp.NewRecoveryCodes();
if (recovery.Length != 8 || recovery.Distinct().Count() != 8 || recovery.Any(code => code.Length != 24))
    throw new Exception("Recovery code generation failed.");
Console.WriteLine("Admin TOTP and recovery checks passed.");
