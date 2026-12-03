#!/usr/bin/env sh
# Confere o conteúdo dos pacotes gerados por `dotnet pack` (plano de melhorias
# 2026-12, item 7). Não publica nada: só lê os .nupkg/.snupkg em $1.
# Uso: scripts/verificar-pacote.sh artifacts
set -eu
dir="${1:-artifacts}"
versao="$(sed -n 's:.*<VersionPrefix>\(.*\)</VersionPrefix>.*:\1:p' Directory.Build.props)"
falhou=0

exigir() {
  # $1 = descrição, $2 = comando que deve ter sucesso
  if sh -c "$2" >/dev/null 2>&1; then
    echo "ok   $1"
  else
    echo "FALHA $1"
    falhou=1
  fi
}

for pacote in Cnab Cnab.Cli; do
  nupkg="$dir/$pacote.$versao.nupkg"
  exigir "$pacote: $nupkg existe" "test -f '$nupkg'"
  exigir "$pacote: .snupkg de símbolos" "test -f '$dir/$pacote.$versao.snupkg'"
  exigir "$pacote: README.md na raiz do pacote" "unzip -l '$nupkg' | grep -q ' README.md$'"
  nuspec="$(unzip -p "$nupkg" "$pacote.nuspec")"
  exigir "$pacote: versão $versao" "printf '%s' '$nuspec' | grep -q '<version>$versao</version>'"
  exigir "$pacote: repositório GitHub com commit" \
    "printf '%s' '$nuspec' | grep -q 'repository type=\"git\" url=\"https://github.com/hadagalberto/cnab-dotnet\" .*commit='"
  exigir "$pacote: licença MIT" "printf '%s' '$nuspec' | grep -q '<license type=\"expression\">MIT</license>'"
  exigir "$pacote: tags" "printf '%s' '$nuspec' | grep -q '<tags>cnab febraban boleto remessa retorno brasil</tags>'"
done

for tfm in net8.0 net10.0; do
  exigir "Cnab: lib/$tfm/Cnab.dll" "unzip -l '$dir/Cnab.$versao.nupkg' | grep -q 'lib/$tfm/Cnab.dll'"
  exigir "Cnab: lib/$tfm/Cnab.xml (documentação)" "unzip -l '$dir/Cnab.$versao.nupkg' | grep -q 'lib/$tfm/Cnab.xml'"
done
exigir "Cnab.Cli: dotnet tool" "unzip -l '$dir/Cnab.Cli.$versao.nupkg' | grep -q 'tools/net10.0/any/DotnetToolSettings.xml'"

exit "$falhou"
