namespace OpenApiCodeGenerator;

/// <summary>
/// Emits fixed JSON converter and type-alias infrastructure into generated source.
/// </summary>
internal sealed class ConverterEmitter
{
    private readonly CodeWriter _writer;

    public ConverterEmitter(CodeWriter writer)
    {
        _writer = writer;
    }

    public void EmitTypeAliasInterface()
    {
        _writer.AppendBlock($"file interface {GeneratedIdentifiers.TypeAliasInterface}<TSelf, TValue>\n    where TSelf : struct, {GeneratedIdentifiers.TypeAliasInterface}<TSelf, TValue>", () =>
        {
            _writer.AppendLine("static abstract TSelf Create(TValue value);");
            _writer.AppendLine();
            _writer.AppendLine("TValue Value { get; }");
        });
        _writer.AppendLine();
    }

    public void EmitBinaryStreamJsonConverter()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.BinaryStreamJsonConverter} : {FrameworkTypeNames.JsonConverter}<{FrameworkTypeNames.Stream}>", () =>
        {
            _writer.AppendBlock($"public override {FrameworkTypeNames.Stream}? Read(ref {FrameworkTypeNames.Utf8JsonReader} reader, {FrameworkTypeNames.Type} typeToConvert, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendBlock($"if (reader.TokenType == {FrameworkTypeNames.JsonTokenType}.Null)", () => _writer.AppendLine("return null;"));
                _writer.AppendLine();
                _writer.AppendBlock($"if (reader.TokenType != {FrameworkTypeNames.JsonTokenType}.String)", () => _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a base64-encoded string for binary content.\");"));
                _writer.AppendLine();
                _writer.AppendLine("string? base64 = reader.GetString();");
                _writer.AppendBlock("if (string.IsNullOrEmpty(base64))", () => _writer.AppendLine($"return new {FrameworkTypeNames.MemoryStream}();"));
                _writer.AppendLine();
                _writer.AppendBlock("try", () =>
                {
                    _writer.AppendLine($"byte[] bytes = {FrameworkTypeNames.Convert}.FromBase64String(base64);");
                    _writer.AppendLine($"return new {FrameworkTypeNames.MemoryStream}(bytes, writable: false);");
                });
                _writer.AppendBlock($"catch ({FrameworkTypeNames.FormatException} exception)", () => _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a base64-encoded string for binary content.\", exception);"));
            });
            _writer.AppendLine();
            _writer.AppendBlock($"public override void Write({FrameworkTypeNames.Utf8JsonWriter} writer, {FrameworkTypeNames.Stream}? value, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendBlock("if (value is null)", () =>
                {
                    _writer.AppendLine("writer.WriteNullValue();");
                    _writer.AppendLine("return;");
                });
                _writer.AppendLine();
                _writer.AppendLine("long originalPosition = 0;");
                _writer.AppendBlock("if (value.CanSeek)", () =>
                {
                    _writer.AppendLine("originalPosition = value.Position;");
                    _writer.AppendLine("value.Position = 0;");
                });
                _writer.AppendLine();
                _writer.AppendBlock("try", () =>
                {
                    _writer.AppendLine($"using var buffer = new {FrameworkTypeNames.MemoryStream}();");
                    _writer.AppendLine("value.CopyTo(buffer);");
                    _writer.AppendLine($"writer.WriteStringValue({FrameworkTypeNames.Convert}.ToBase64String(buffer.ToArray()));");
                });
                _writer.AppendBlock("finally", () => _writer.AppendBlock("if (value.CanSeek)", () => _writer.AppendLine("value.Position = originalPosition;")));
            });
        });
        _writer.AppendLine();
    }

    public void EmitDurationJsonConverter()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.DurationJsonConverter} : JsonConverter<TimeSpan>", () =>
        {
            _writer.AppendBlock("public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)", () =>
            {
                _writer.AppendBlock("if (reader.TokenType != JsonTokenType.String)", () => _writer.AppendLine("throw new JsonException(\"Expected an ISO-8601 duration string.\");"));
                _writer.AppendLine();
                _writer.AppendLine("string? value = reader.GetString();");
                _writer.AppendBlock("if (value is null)", () => _writer.AppendLine("throw new JsonException(\"Expected an ISO-8601 duration string.\");"));
                _writer.AppendLine();
                _writer.AppendBlock("try", () => _writer.AppendLine("return XmlConvert.ToTimeSpan(value);"));
                _writer.AppendBlock("catch (FormatException exception)", () => _writer.AppendLine("throw new JsonException(\"Expected an ISO-8601 duration string.\", exception);"));
            });
            _writer.AppendLine();
            _writer.AppendBlock("public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options)", () => _writer.AppendLine("writer.WriteStringValue(XmlConvert.ToString(value));"));
        });
        _writer.AppendLine();
    }

    public void EmitGenericTypeAliasJsonConverter()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.TypeAliasJsonConverter}<TAlias, TValue> : {FrameworkTypeNames.JsonConverter}<TAlias>\n    where TAlias : struct, {GeneratedIdentifiers.TypeAliasInterface}<TAlias, TValue>", () =>
        {
            _writer.AppendBlock($"public override TAlias Read(ref {FrameworkTypeNames.Utf8JsonReader} reader, {FrameworkTypeNames.Type} typeToConvert, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendLine($"TValue value = {FrameworkTypeNames.JsonSerializer}.Deserialize<TValue>(ref reader, options)!;");
                _writer.AppendLine("return TAlias.Create(value);");
            });
            _writer.AppendLine();
            _writer.AppendBlock($"public override void Write({FrameworkTypeNames.Utf8JsonWriter} writer, TAlias value, {FrameworkTypeNames.JsonSerializerOptions} options)", () => _writer.AppendLine($"{FrameworkTypeNames.JsonSerializer}.Serialize(writer, value.Value, options);"));
        });
        _writer.AppendLine();
    }

    public void EmitBinaryStreamTypeAliasJsonConverter()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.BinaryStreamTypeAliasJsonConverter}<TAlias, TValue> : {FrameworkTypeNames.JsonConverter}<TAlias>\n    where TAlias : struct, {GeneratedIdentifiers.TypeAliasInterface}<TAlias, TValue>\n    where TValue : {FrameworkTypeNames.Stream}?", () =>
        {
            _writer.AppendLine($"private static readonly {GeneratedIdentifiers.BinaryStreamJsonConverter} StreamConverter = new();");
            _writer.AppendLine();
            _writer.AppendBlock($"public override TAlias Read(ref {FrameworkTypeNames.Utf8JsonReader} reader, {FrameworkTypeNames.Type} typeToConvert, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendLine($"{FrameworkTypeNames.Stream} stream = StreamConverter.Read(ref reader, typeof({FrameworkTypeNames.Stream}), options) ?? new {FrameworkTypeNames.MemoryStream}();");
                _writer.AppendLine("return TAlias.Create((TValue)(object)stream);");
            });
            _writer.AppendLine();
            _writer.AppendBlock($"public override void Write({FrameworkTypeNames.Utf8JsonWriter} writer, TAlias value, {FrameworkTypeNames.JsonSerializerOptions} options)", () => _writer.AppendLine("StreamConverter.Write(writer, value.Value, options);"));
        });
        _writer.AppendLine();
    }

    public void EmitDurationTypeAliasJsonConverter()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.DurationTypeAliasJsonConverter}<TAlias, TValue> : JsonConverter<TAlias>\n    where TAlias : struct, {GeneratedIdentifiers.TypeAliasInterface}<TAlias, TValue>", () =>
        {
            _writer.AppendLine($"private static readonly {GeneratedIdentifiers.DurationJsonConverter} DurationConverter = new();");
            _writer.AppendLine();
            _writer.AppendBlock("public override TAlias Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)", () =>
            {
                _writer.AppendBlock("if (reader.TokenType == JsonTokenType.Null)", () =>
                {
                    _writer.AppendBlock("if (default(TValue) is null)", () => _writer.AppendLine("return TAlias.Create(default!);"));
                    _writer.AppendLine();
                    _writer.AppendLine("throw new JsonException(\"Expected an ISO-8601 duration string.\");");
                });
                _writer.AppendLine();
                _writer.AppendLine("TimeSpan duration = DurationConverter.Read(ref reader, typeof(TimeSpan), options);");
                _writer.AppendLine("return TAlias.Create((TValue)(object)duration);");
            });
            _writer.AppendLine();
            _writer.AppendBlock("public override void Write(Utf8JsonWriter writer, TAlias value, JsonSerializerOptions options)", () =>
            {
                _writer.AppendBlock("if (value.Value is null)", () =>
                {
                    _writer.AppendLine("writer.WriteNullValue();");
                    _writer.AppendLine("return;");
                });
                _writer.AppendLine();
                _writer.AppendLine("DurationConverter.Write(writer, (TimeSpan)(object)value.Value, options);");
            });
        });
        _writer.AppendLine();
    }
}
