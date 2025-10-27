using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using BlazzorDbzPersonagem.Models;

namespace BlazzorDbzPersonagem.Services
{
    public class DragonBallService
    {
        private readonly HttpClient _http;

        public DragonBallService(HttpClient http)
        {
            _http = http;
        }

        public async Task<CharacterDto?> GetCharacterAsync(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) return null;

            try
            {
                // Endpoint conforme informado: /api/characters/{id}
                var resp = await _http.GetAsync($"/api/characters/{id}", cancellationToken);

                if (resp.StatusCode == HttpStatusCode.NotFound) return null;
                resp.EnsureSuccessStatusCode();

                var json = await resp.Content.ReadAsStringAsync(cancellationToken);

                // Usa JsonNode para ser resistente a pequenas diferenças no JSON
                var node = JsonNode.Parse(json);
                if (node == null) return null;

                // Tenta extrair propriedades em inglês/português com fallback
                string? name = node["name"]?.GetValue<string?>()
                              ?? node["nome"]?.GetValue<string?>()
                              ?? node["Name"]?.GetValue<string?>();

                string? planet = node["planet"]?.GetValue<string?>()
                               ?? node["planeta"]?.GetValue<string?>()
                               ?? node["homeworld"]?.GetValue<string?>();

                // Transformations pode ser um array (strings) ou um campo qualquer
                List<string> transformations = new();

                // Procura por chaves possíveis que contenham transformações
                string[] possibleTransformationKeys = { "transformations", "transformacoes", "transforms", "forms" };
                foreach (var key in possibleTransformationKeys)
                {
                    if (node[key] is JsonArray arr)
                    {
                        foreach (var item in arr)
                        {
                            if (item is JsonValue v)
                            {
                                var s = v.GetValue<string?>();
                                if (!string.IsNullOrWhiteSpace(s)) transformations.Add(s);
                            }
                            else if (item is JsonNode n && n["name"] != null)
                            {
                                var s = n["name"]?.GetValue<string?>();
                                if (!string.IsNullOrWhiteSpace(s)) transformations.Add(s);
                            }
                        }
                        if (transformations.Count > 0) break;
                    }
                }

                // Se não encontrou array, tenta procurar texto em um campo "transformation" ou "transformations" como string
                if (transformations.Count == 0)
                {
                    foreach (var key in possibleTransformationKeys)
                    {
                        var val = node[key]?.GetValue<string?>();
                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            // separa por vírgula por segurança
                            var parts = val.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                            transformations.AddRange(parts);
                            break;
                        }
                    }
                }

                // Se ainda vazio, tenta localizar em "abilities", "special"
                if (transformations.Count == 0)
                {
                    if (node["abilities"] is JsonArray abilArr)
                    {
                        foreach (var item in abilArr)
                        {
                            var s = item?.GetValue<string?>();
                            if (!string.IsNullOrWhiteSpace(s)) transformations.Add(s);
                        }
                    }
                }

                var dto = new CharacterDto
                {
                    Id = id,
                    Name = name ?? $"Personagem #{id}",
                    Planet = planet ?? "Desconhecido",
                    Transformations = transformations
                };

                return dto;
            }
            catch (HttpRequestException)
            {
                // tratar erro de rede / HTTP
                throw;
            }
            catch (Exception)
            {
                // Para debugging, você pode logar aqui.
                throw;
            }
        }
    }
}
