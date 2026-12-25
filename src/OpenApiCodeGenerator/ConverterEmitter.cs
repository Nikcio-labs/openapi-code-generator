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

    public void EmitBinaryStreamCollectionJsonConverterFactory()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.BinaryStreamCollectionJsonConverterFactory} : {FrameworkTypeNames.JsonConverterFactory}", () =>
        {
            _writer.AppendBlock($"public override bool CanConvert({FrameworkTypeNames.Type} typeToConvert)", () => _writer.AppendLine("return ContainsBinaryStream(typeToConvert);"));
            _writer.AppendLine();
            _writer.AppendBlock($"public override {FrameworkTypeNames.JsonConverter} CreateConverter({FrameworkTypeNames.Type} typeToConvert, {FrameworkTypeNames.JsonSerializerOptions} options)", () => _writer.AppendLine("return CreateConverterForType(typeToConvert);"));
            _writer.AppendLine();
            _writer.AppendBlock($"internal static {FrameworkTypeNames.JsonConverter} CreateConverterForType({FrameworkTypeNames.Type} typeToConvert)", () =>
            {
                _writer.AppendBlock($"if (typeToConvert == typeof({FrameworkTypeNames.Stream}))", () => _writer.AppendLine($"return new {GeneratedIdentifiers.BinaryStreamJsonConverter}();"));
                _writer.AppendLine();
                _writer.AppendBlock("if (typeToConvert.IsGenericType)", () =>
                {
                    _writer.AppendLine($"{FrameworkTypeNames.Type} genericType = typeToConvert.GetGenericTypeDefinition();");
                    _writer.AppendLine($"{FrameworkTypeNames.Type}[] typeArguments = typeToConvert.GetGenericArguments();");
                    _writer.AppendBlock($"if (genericType == typeof({FrameworkTypeNames.IReadOnlyList}<>) || genericType == typeof({FrameworkTypeNames.List}<>))", () =>
                    {
                        _writer.AppendLine($"{FrameworkTypeNames.Type} converterType = typeof({GeneratedIdentifiers.BinaryStreamListJsonConverter}<,>).MakeGenericType(typeToConvert, typeArguments[0]);");
                        _writer.AppendLine($"return ({FrameworkTypeNames.JsonConverter}){FrameworkTypeNames.Activator}.CreateInstance(converterType)!;");
                    });
                    _writer.AppendLine();
                    _writer.AppendBlock($"if ((genericType == typeof({FrameworkTypeNames.IReadOnlyDictionary}<,>) || genericType == typeof({FrameworkTypeNames.Dictionary}<,>)) && typeArguments[0] == typeof(string))", () =>
                    {
                        _writer.AppendLine($"{FrameworkTypeNames.Type} converterType = typeof({GeneratedIdentifiers.BinaryStreamDictionaryJsonConverter}<,>).MakeGenericType(typeToConvert, typeArguments[1]);");
                        _writer.AppendLine($"return ({FrameworkTypeNames.JsonConverter}){FrameworkTypeNames.Activator}.CreateInstance(converterType)!;");
                    });
                });
                _writer.AppendLine();
                _writer.AppendLine($"throw new {FrameworkTypeNames.NotSupportedException}(\"Unsupported binary stream collection type.\");");
            });
            _writer.AppendLine();
            _writer.AppendBlock($"private static bool ContainsBinaryStream({FrameworkTypeNames.Type} typeToConvert)", () =>
            {
                _writer.AppendBlock($"if (typeToConvert == typeof({FrameworkTypeNames.Stream}))", () => _writer.AppendLine("return true;"));
                _writer.AppendLine();
                _writer.AppendBlock("if (!typeToConvert.IsGenericType)", () => _writer.AppendLine("return false;"));
                _writer.AppendLine();
                _writer.AppendLine($"{FrameworkTypeNames.Type} genericType = typeToConvert.GetGenericTypeDefinition();");
                _writer.AppendLine($"{FrameworkTypeNames.Type}[] typeArguments = typeToConvert.GetGenericArguments();");
                _writer.AppendBlock($"if (genericType == typeof({FrameworkTypeNames.IReadOnlyList}<>) || genericType == typeof({FrameworkTypeNames.List}<>))", () => _writer.AppendLine("return ContainsBinaryStream(typeArguments[0]);"));
                _writer.AppendBlock($"if ((genericType == typeof({FrameworkTypeNames.IReadOnlyDictionary}<,>) || genericType == typeof({FrameworkTypeNames.Dictionary}<,>)) && typeArguments[0] == typeof(string))", () => _writer.AppendLine("return ContainsBinaryStream(typeArguments[1]);"));
                _writer.AppendLine("return false;");
            });
        });
        _writer.AppendLine();
    }

    public void EmitBinaryStreamListJsonConverter()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.BinaryStreamListJsonConverter}<TCollection, TElement> : {FrameworkTypeNames.JsonConverter}<TCollection>\n    where TCollection : class", () =>
        {
            _writer.AppendLine($"private static readonly {FrameworkTypeNames.JsonConverter}<TElement> ElementConverter = ({FrameworkTypeNames.JsonConverter}<TElement>){GeneratedIdentifiers.BinaryStreamCollectionJsonConverterFactory}.CreateConverterForType(typeof(TElement));");
            _writer.AppendLine();
            _writer.AppendBlock($"public override TCollection? Read(ref {FrameworkTypeNames.Utf8JsonReader} reader, {FrameworkTypeNames.Type} typeToConvert, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendBlock($"if (reader.TokenType == {FrameworkTypeNames.JsonTokenType}.Null)", () => _writer.AppendLine("return null;"));
                _writer.AppendLine();
                _writer.AppendBlock($"if (reader.TokenType != {FrameworkTypeNames.JsonTokenType}.StartArray)", () => _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a JSON array for binary stream content.\");"));
                _writer.AppendLine();
                _writer.AppendLine($"{FrameworkTypeNames.List}<TElement> items = new();");
                _writer.AppendBlock("while (reader.Read())", () =>
                {
                    _writer.AppendBlock($"if (reader.TokenType == {FrameworkTypeNames.JsonTokenType}.EndArray)", () => _writer.AppendLine("return (TCollection)(object)items;"));
                    _writer.AppendLine();
                    _writer.AppendLine("TElement? item = ElementConverter.Read(ref reader, typeof(TElement), options);");
                    _writer.AppendLine("items.Add(item!);");
                });
                _writer.AppendLine();
                _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a JSON array for binary stream content.\");");
            });
            _writer.AppendLine();
            _writer.AppendBlock($"public override void Write({FrameworkTypeNames.Utf8JsonWriter} writer, TCollection value, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendBlock("if (value is null)", () =>
                {
                    _writer.AppendLine("writer.WriteNullValue();");
                    _writer.AppendLine("return;");
                });
                _writer.AppendLine();
                _writer.AppendLine("writer.WriteStartArray();");
                _writer.AppendBlock($"foreach (TElement item in ({FrameworkTypeNames.IReadOnlyList}<TElement>)(object)value)", () => _writer.AppendLine("ElementConverter.Write(writer, item, options);"));
                _writer.AppendLine("writer.WriteEndArray();");
            });
        });
        _writer.AppendLine();
    }

    public void EmitBinaryStreamDictionaryJsonConverter()
    {
        _writer.AppendBlock($"file sealed class {GeneratedIdentifiers.BinaryStreamDictionaryJsonConverter}<TCollection, TValue> : {FrameworkTypeNames.JsonConverter}<TCollection>\n    where TCollection : class", () =>
        {
            _writer.AppendLine($"private static readonly {FrameworkTypeNames.JsonConverter}<TValue> ValueConverter = ({FrameworkTypeNames.JsonConverter}<TValue>){GeneratedIdentifiers.BinaryStreamCollectionJsonConverterFactory}.CreateConverterForType(typeof(TValue));");
            _writer.AppendLine();
            _writer.AppendBlock($"public override TCollection? Read(ref {FrameworkTypeNames.Utf8JsonReader} reader, {FrameworkTypeNames.Type} typeToConvert, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendBlock($"if (reader.TokenType == {FrameworkTypeNames.JsonTokenType}.Null)", () => _writer.AppendLine("return null;"));
                _writer.AppendLine();
                _writer.AppendBlock($"if (reader.TokenType != {FrameworkTypeNames.JsonTokenType}.StartObject)", () => _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a JSON object for binary stream content.\");"));
                _writer.AppendLine();
                _writer.AppendLine($"{FrameworkTypeNames.Dictionary}<string, TValue> items = new({FrameworkTypeNames.StringComparer}.Ordinal);");
                _writer.AppendBlock("while (reader.Read())", () =>
                {
                    _writer.AppendBlock($"if (reader.TokenType == {FrameworkTypeNames.JsonTokenType}.EndObject)", () => _writer.AppendLine("return (TCollection)(object)items;"));
                    _writer.AppendLine();
                    _writer.AppendBlock($"if (reader.TokenType != {FrameworkTypeNames.JsonTokenType}.PropertyName)", () => _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a JSON property name for binary stream content.\");"));
                    _writer.AppendLine();
                    _writer.AppendLine("string? propertyName = reader.GetString();");
                    _writer.AppendBlock("if (propertyName is null)", () => _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a JSON property name for binary stream content.\");"));
                    _writer.AppendLine();
                    _writer.AppendBlock("if (!reader.Read())", () => _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a JSON property value for binary stream content.\");"));
                    _writer.AppendLine();
                    _writer.AppendLine("TValue? value = ValueConverter.Read(ref reader, typeof(TValue), options);");
                    _writer.AppendLine("items[propertyName] = value!;");
                });
                _writer.AppendLine();
                _writer.AppendLine($"throw new {FrameworkTypeNames.JsonException}(\"Expected a JSON object for binary stream content.\");");
            });
            _writer.AppendLine();
            _writer.AppendBlock($"public override void Write({FrameworkTypeNames.Utf8JsonWriter} writer, TCollection value, {FrameworkTypeNames.JsonSerializerOptions} options)", () =>
            {
                _writer.AppendBlock("if (value is null)", () =>
                {
                    _writer.AppendLine("writer.WriteNullValue();");
                    _writer.AppendLine("return;");
                });
                _writer.AppendLine();
                _writer.AppendLine("writer.WriteStartObject();");
                _writer.AppendBlock($"foreach ({FrameworkTypeNames.KeyValuePair}<string, TValue> entry in ({FrameworkTypeNames.IReadOnlyDictionary}<string, TValue>)(object)value)", () =>
                {
                    _writer.AppendLine("writer.WritePropertyName(entry.Key);");
                    _writer.AppendLine("ValueConverter.Write(writer, entry.Value, options);");
                });
                _writer.AppendLine("writer.WriteEndObject();");
            });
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
}
