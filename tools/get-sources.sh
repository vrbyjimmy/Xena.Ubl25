#!/usr/bin/env bash
# Downloads the OASIS UBL 2.5 distribution and extracts what the generator reads into tools/schemas (not committed):
#   tools/schemas/ubl-2.5            the schemas with their documentation (xsd/)
#   tools/schemas/ubl-2.5-codelists  the genericode code lists (cl/gc)
# The schemas embedded in Xena.Ubl25 (Xena.Ubl25/Schemas) are the runtime schemas (xsdrt/) of the same distribution.
set -euo pipefail
cd "$(dirname "$0")"
url=https://docs.oasis-open.org/ubl/os-UBL-2.5/UBL-2.5.zip
sha256=5c90bbd9380cb9a3acf7aa357722c13fc61c1fff63cbf3f3b9649b91bef53f5d
mkdir -p schemas
zip=schemas/UBL-2.5.zip
[ -f "$zip" ] || curl -fsSL -o "$zip" "$url"
echo "$sha256  $zip" | sha256sum -c -
rm -rf schemas/ubl-2.5 schemas/ubl-2.5-codelists schemas/tmp
mkdir schemas/tmp
unzip -q "$zip" 'os-UBL-2.5/xsd/*' 'os-UBL-2.5/cl/gc/*' -d schemas/tmp
mv schemas/tmp/os-UBL-2.5/xsd schemas/ubl-2.5
mv schemas/tmp/os-UBL-2.5/cl/gc schemas/ubl-2.5-codelists
rm -rf schemas/tmp
