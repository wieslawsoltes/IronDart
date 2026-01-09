import 'dart:io';
import 'dart:typed_data';

void main() {
  final file = File('hello.dill');
  final bytes = file.readAsBytesSync();
  final size = bytes.length;
  final data = ByteData.sublistView(Uint8List.fromList(bytes));
  
  // Get library offsets from component index
  int pos = size - 4;
  final componentFileSize = data.getUint32(pos, Endian.big);
  pos -= 4;
  final libraryCount = data.getUint32(pos, Endian.big);
  pos -= 4 * (libraryCount + 1);
  
  final libraryOffsets = <int>[];
  for (int i = 0; i <= libraryCount; i++) {
    libraryOffsets.add(data.getUint32(pos + i * 4, Endian.big));
  }
  
  print('=== Analyzing User Library (last library) ===');
  final userLibIdx = libraryCount - 1;
  final libStart = libraryOffsets[userLibIdx];
  final libEnd = libraryOffsets[userLibIdx + 1];
  print('Library $userLibIdx: offset $libStart to $libEnd');
  
  // Parse library following Kernel binary format
  var reader = Reader(bytes, libStart);
  
  // Tag (should be 2 for Library)
  final tag = reader.readByte();
  print('Tag: $tag (Library tag = 2)');
  
  // Flags
  final flags = reader.readByte();
  print('Flags: $flags');
  
  // Language version
  final langMajor = reader.readUInt30();
  final langMinor = reader.readUInt30();
  print('Language: $langMajor.$langMinor');
  
  // CanonicalNameReference
  final canonNameRef = reader.readUInt30();
  print('CanonicalName ref: $canonNameRef');
  
  // Name (inline string)
  final name = reader.readStringReference();
  print('Name: "$name"');
  
  // FileUri
  final fileUri = reader.readUriReference();
  print('FileUri: "$fileUri"');
  
  // ProblemAsJson list
  final problemsCount = reader.readUInt30();
  print('Problems count: $problemsCount');
  for (int i = 0; i < problemsCount; i++) {
    reader.readStringReference(); // skip problems
  }
  
  // Annotations
  final annotationsCount = reader.readUInt30();
  print('Annotations count: $annotationsCount');
  for (int i = 0; i < annotationsCount; i++) {
    // Skip annotations - they are expressions
    skipExpression(reader);
  }
  
  // Dependencies
  final depsCount = reader.readUInt30();
  print('Dependencies count: $depsCount');
  for (int i = 0; i < depsCount; i++) {
    skipLibraryDependency(reader);
  }
  
  // Additional exports
  final exportsCount = reader.readUInt30();
  print('Additional exports: $exportsCount');
  for (int i = 0; i < exportsCount; i++) {
    reader.readUInt30(); // reference
    reader.readUInt30(); // name
  }
  
  // Parts
  final partsCount = reader.readUInt30();
  print('Parts count: $partsCount');
  for (int i = 0; i < partsCount; i++) {
    skipLibraryPart(reader);
  }
  
  // Typedefs
  final typedefsCount = reader.readUInt30();
  print('Typedefs count: $typedefsCount');
  for (int i = 0; i < typedefsCount; i++) {
    skipTypedef(reader);
  }
  
  // Classes
  final classesCount = reader.readUInt30();
  print('Classes count: $classesCount');
  for (int i = 0; i < classesCount; i++) {
    print('  Parsing class $i...');
    parseClass(reader, i);
  }
  
  // Extensions
  final extensionsCount = reader.readUInt30();
  print('Extensions count: $extensionsCount');
  for (int i = 0; i < extensionsCount; i++) {
    skipExtension(reader);
  }
  
  // Extension type declarations
  final extTypesCount = reader.readUInt30();
  print('Extension types count: $extTypesCount');
  
  // Fields
  final fieldsCount = reader.readUInt30();
  print('Fields count: $fieldsCount');
  for (int i = 0; i < fieldsCount; i++) {
    parseField(reader, i);
  }
  
  // Procedures  
  final proceduresCount = reader.readUInt30();
  print('Procedures count: $proceduresCount');
  for (int i = 0; i < proceduresCount; i++) {
    parseProcedure(reader, i);
  }
}

class Reader {
  final List<int> bytes;
  int pos;
  
  Reader(this.bytes, this.pos);
  
  int readByte() => bytes[pos++];
  
  int readUInt30() {
    int byte1 = bytes[pos++];
    if (byte1 < 0x80) return byte1;
    if (byte1 < 0xC0) {
      return ((byte1 & 0x3F) << 8) | bytes[pos++];
    }
    return ((byte1 & 0x3F) << 24) | 
           (bytes[pos++] << 16) | 
           (bytes[pos++] << 8) | 
           bytes[pos++];
  }
  
  String readStringReference() {
    final len = readUInt30();
    if (len == 0) return '';
    final str = String.fromCharCodes(bytes.sublist(pos, pos + len));
    pos += len;
    return str;
  }
  
  String readUriReference() {
    // URI reference is stored same as string
    return readStringReference();
  }
  
  void skipBytes(int n) {
    pos += n;
  }
}

void skipExpression(Reader r) {
  final tag = r.readByte();
  // Just skip a reasonable amount - this is a simplification
  // In reality we'd need to parse the full expression tree
  // For now, let's try to detect common patterns
  throw 'Expression parsing not implemented (tag=$tag)';
}

void skipLibraryDependency(Reader r) {
  r.readByte(); // flags
  final annotations = r.readUInt30();
  for (int i = 0; i < annotations; i++) {
    // skip expressions - risky
  }
  r.readUInt30(); // target library reference
  r.readStringReference(); // name
  final combinators = r.readUInt30();
  for (int i = 0; i < combinators; i++) {
    r.readByte(); // show/hide
    final names = r.readUInt30();
    for (int j = 0; j < names; j++) {
      r.readStringReference();
    }
  }
}

void skipLibraryPart(Reader r) {
  final annotations = r.readUInt30();
  for (int i = 0; i < annotations; i++) {
    // skip
  }
  r.readUriReference(); // partUri
}

void skipTypedef(Reader r) {
  r.readUInt30(); // canonical name
  r.readUriReference();
  r.readUInt30(); // fileOffset
  r.readStringReference(); // name
  final annotations = r.readUInt30();
  // ... complex, skip
}

void parseClass(Reader r, int index) {
  final tag = r.readByte();
  if (tag != 3) {
    print('    Unexpected class tag: $tag');
    return;
  }
  
  final canonName = r.readUInt30();
  final uri = r.readUriReference();
  final startOffset = r.readUInt30();
  final fileOffset = r.readUInt30();
  final endOffset = r.readUInt30();
  final flags = r.readUInt30();
  final name = r.readStringReference();
  
  print('    Class: "$name" (canon=$canonName, uri="${uri.isEmpty ? "<empty>" : uri}")');
  
  // We could continue parsing but this shows the structure works
}

void skipExtension(Reader r) {
  // Skip extension - complex structure
}

void parseField(Reader r, int index) {
  final tag = r.readByte();
  print('  Field $index tag: $tag');
  
  final canonName = r.readUInt30();
  final uri = r.readUriReference();
  final fileOffset = r.readUInt30();
  final endOffset = r.readUInt30();
  final flags = r.readUInt30();
  final name = r.readStringReference();
  
  print('    Name: "$name"');
}

void parseProcedure(Reader r, int index) {
  final tag = r.readByte();
  print('  Procedure $index tag: $tag');
  
  if (tag != 11) {
    print('    Unexpected procedure tag');
    return;
  }
  
  final canonName = r.readUInt30();
  final uri = r.readUriReference();
  final startOffset = r.readUInt30();
  final fileOffset = r.readUInt30();
  final endOffset = r.readUInt30();
  final kind = r.readByte();
  final stubKind = r.readByte();
  final flags = r.readUInt30();
  final name = r.readStringReference();
  
  print('    Name: "$name" (canon=$canonName, kind=$kind)');
}
