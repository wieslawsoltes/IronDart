// analyze_dill.dart - Analyze structure of a .dill file by reading raw bytes
import 'dart:io';
import 'dart:typed_data';

void main() {
  final file = File('bin/Debug/net8.0/dart/hello.dill');
  final bytes = file.readAsBytesSync();
  
  print('File size: ${bytes.length}');
  
  // Read magic
  final magic = readUint32BE(bytes, 0);
  print('Magic: 0x${magic.toRadixString(16).padLeft(8, '0')}');
  
  // Read version
  final version = readUint32BE(bytes, 4);
  print('Version: $version');
  
  // Read SDK hash (10 bytes)
  final sdkHash = String.fromCharCodes(bytes.sublist(8, 18));
  print('SDK Hash: $sdkHash');
  
  // Read component index from the end
  final fileLength = bytes.length;
  final componentFileSize = readUint32BE(bytes, fileLength - 4);
  final libraryCount = readUint32BE(bytes, fileLength - 8);
  
  print('Component file size: $componentFileSize');
  print('Library count: $libraryCount');
  
  // Calculate index start
  final numFields = 9 + (libraryCount + 1) + 2;
  final indexStart = fileLength - numFields * 4;
  print('Index starts at: $indexStart');
  
  var offset = indexStart;
  final binaryOffsetForSourceTable = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForConstantTable = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForConstantTableIndex = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForCanonicalNames = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForMetadataPayloads = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForMetadataMappings = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForStringTable = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForStartOfComponentIndex = readUint32BE(bytes, offset); offset += 4;
  final mainMethodReference = readUint32BE(bytes, offset); offset += 4;
  
  print('');
  print('=== Component Index ===');
  print('Source table offset: $binaryOffsetForSourceTable');
  print('Constant table offset: $binaryOffsetForConstantTable');
  print('Constant table index offset: $binaryOffsetForConstantTableIndex');
  print('Canonical names offset: $binaryOffsetForCanonicalNames');
  print('Metadata payloads offset: $binaryOffsetForMetadataPayloads');
  print('Metadata mappings offset: $binaryOffsetForMetadataMappings');
  print('String table offset: $binaryOffsetForStringTable');
  print('Component index start offset: $binaryOffsetForStartOfComponentIndex');
  print('Main method reference: $mainMethodReference');
  
  // Read library offsets
  print('');
  print('=== Library Offsets ===');
  final libraryOffsets = <int>[];
  for (var i = 0; i <= libraryCount; i++) {
    final libOffset = readUint32BE(bytes, offset);
    libraryOffsets.add(libOffset);
    offset += 4;
  }
  
  for (var i = 0; i < libraryCount; i++) {
    final start = libraryOffsets[i];
    final end = libraryOffsets[i + 1];
    print('Library $i: $start - $end (${end - start} bytes)');
  }
  
  // Read string table
  print('');
  print('=== String Table ===');
  var stringOffset = binaryOffsetForStringTable;
  final stringCount = readUInt30(bytes, stringOffset);
  print('String count: $stringCount');
  
  // Now let's look at library 0 (likely user code)
  print('');
  print('=== Library 0 (User Code) ===');
  final userLibStart = libraryOffsets[0];
  final userLibEnd = libraryOffsets[1];
  print('User library: $userLibStart - $userLibEnd (${userLibEnd - userLibStart} bytes)');
  
  // Dump first 100 bytes of user library
  print('');
  print('First 100 bytes of user library:');
  var pos = userLibStart;
  
  // Library format:
  // flags (1 byte)
  // languageVersionMajor (UInt30)
  // languageVersionMinor (UInt30)
  // canonicalNameIndex (UInt30)
  // name (StringReference)
  // fileUri (UInt30)
  // problemsAsJson (List<UInt8>)
  // annotations (List<Expression>)
  // dependencies (List<LibraryDependency>)
  // additionalExports (List<Reference>)
  // parts (List<LibraryPart>)
  // typedefs (List<Typedef>)
  // classes (List<Class>)
  // extensions (List<Extension>)
  // extensionTypeDeclarations (List<ExtensionTypeDeclaration>)
  // fields (List<Field>)
  // procedures (List<Procedure>)
  
  final flags = bytes[pos++];
  print('Flags: 0x${flags.toRadixString(16)}');
  
  var uint30Result = readUInt30WithPos(bytes, pos);
  final versionMajor = uint30Result[0];
  pos = uint30Result[1];
  
  uint30Result = readUInt30WithPos(bytes, pos);
  final versionMinor = uint30Result[0];
  pos = uint30Result[1];
  
  print('Language version: $versionMajor.$versionMinor');
  
  uint30Result = readUInt30WithPos(bytes, pos);
  final canonicalNameIndex = uint30Result[0];
  pos = uint30Result[1];
  print('Canonical name index: $canonicalNameIndex');
  
  uint30Result = readUInt30WithPos(bytes, pos);
  final nameRef = uint30Result[0];
  pos = uint30Result[1];
  print('Name reference: $nameRef');
  
  uint30Result = readUInt30WithPos(bytes, pos);
  final fileUri = uint30Result[0];
  pos = uint30Result[1];
  print('File URI reference: $fileUri');
  
  // problemsAsJson (List<UInt8>) - length-prefixed
  uint30Result = readUInt30WithPos(bytes, pos);
  final problemsLen = uint30Result[0];
  pos = uint30Result[1];
  print('Problems JSON length: $problemsLen');
  pos += problemsLen;
  
  // annotations (List<Expression>) - just count
  uint30Result = readUInt30WithPos(bytes, pos);
  final annotationsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Annotations count: $annotationsCount');
  // Skip annotations (each is an Expression)
  
  // dependencies (List<LibraryDependency>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final depsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Dependencies count: $depsCount');
  
  // Skip through dependencies
  for (var i = 0; i < depsCount && i < 20; i++) {
    if (pos >= bytes.length - 10) break;
    pos += 1; // flags
    uint30Result = readUInt30WithPos(bytes, pos); pos = uint30Result[1]; // annotations count
    uint30Result = readUInt30WithPos(bytes, pos); pos = uint30Result[1]; // targetLibrary ref
    uint30Result = readUInt30WithPos(bytes, pos); pos = uint30Result[1]; // name ref  
    uint30Result = readUInt30WithPos(bytes, pos);
    final combCount = uint30Result[0];
    pos = uint30Result[1]; // combinators count
    for (var j = 0; j < combCount && pos < bytes.length - 10; j++) {
      pos += 1; // isShow
      uint30Result = readUInt30WithPos(bytes, pos);
      final nameCount = uint30Result[0];
      pos = uint30Result[1];
      for (var k = 0; k < nameCount && pos < bytes.length - 10; k++) {
        uint30Result = readUInt30WithPos(bytes, pos); pos = uint30Result[1]; // name ref
      }
    }
  }
  print('After dependencies position: $pos');
  
  // additionalExports (List<Reference>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final exportsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Additional exports count: $exportsCount');
  for (var i = 0; i < exportsCount; i++) {
    uint30Result = readUInt30WithPos(bytes, pos); pos = uint30Result[1];
  }
  
  // parts (List<LibraryPart>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final partsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Parts count: $partsCount');
  
  // typedefs (List<Typedef>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final typedefsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Typedefs count: $typedefsCount');
  
  // classes (List<Class>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final classesCount = uint30Result[0];
  pos = uint30Result[1];
  print('Classes count: $classesCount');
  
  // extensions (List<Extension>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final extensionsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Extensions count: $extensionsCount');
  
  // extensionTypeDeclarations (List<ExtensionTypeDeclaration>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final extTypeDeclsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Extension type declarations count: $extTypeDeclsCount');
  
  // fields (List<Field>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final fieldsCount = uint30Result[0];
  pos = uint30Result[1];
  print('Fields count: $fieldsCount');
  
  // procedures (List<Procedure>)
  uint30Result = readUInt30WithPos(bytes, pos);
  final proceduresCount = uint30Result[0];
  pos = uint30Result[1];
  print('Procedures count: $proceduresCount');
  
  print('');
  print('Position after header: $pos');
  print('');
  
  // Now parse the first (and only) procedure - main
  if (proceduresCount > 0) {
    print('=== Procedure 0 (main) ===');
    
    // Procedure format:
    // canonicalNameIndex (UInt30)
    // fileUri (UInt30)
    // startFileOffset (UInt30)
    // fileOffset (UInt30)
    // fileEndOffset (UInt30)
    // kind (1 byte)
    // stubKind (1 byte)
    // flags (UInt30)
    // name (StringReference)
    // annotations (List<Expression>)
    // function (FunctionNode)
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final procCanonicalName = uint30Result[0];
    pos = uint30Result[1];
    print('Canonical name index: $procCanonicalName');
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final procFileUri = uint30Result[0];
    pos = uint30Result[1];
    print('File URI: $procFileUri');
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final startFileOffset = uint30Result[0];
    pos = uint30Result[1];
    print('Start file offset: $startFileOffset');
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final fileOffset = uint30Result[0];
    pos = uint30Result[1];
    print('File offset: $fileOffset');
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final fileEndOffset = uint30Result[0];
    pos = uint30Result[1];
    print('File end offset: $fileEndOffset');
    
    final kind = bytes[pos++];
    print('Kind: $kind');
    
    final stubKind = bytes[pos++];
    print('Stub kind: $stubKind');
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final procFlags = uint30Result[0];
    pos = uint30Result[1];
    print('Flags: 0x${procFlags.toRadixString(16)}');
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final procName = uint30Result[0];
    pos = uint30Result[1];
    print('Name reference: $procName');
    
    uint30Result = readUInt30WithPos(bytes, pos);
    final procAnnotations = uint30Result[0];
    pos = uint30Result[1];
    print('Annotations count: $procAnnotations');
    
    print('');
    print('Position before FunctionNode: $pos');
    
    // FunctionNode format (tag 0x30):
    // tag (1 byte) = 0x30 for FunctionNode
    // ...
    
    final functionTag = bytes[pos++];
    print('Function tag: 0x${functionTag.toRadixString(16)}');
    
    // For now, just show the next few bytes to understand structure
    print('Next 20 bytes: ${bytes.sublist(pos, pos + 20).map((b) => '0x${b.toRadixString(16).padLeft(2, '0')}').join(' ')}');
  }
  
  // Dump strings from string table
  print('');
  print('=== String Table Dump ===');
  var sPos = binaryOffsetForStringTable;
  var r = readUInt30WithPos(bytes, sPos);
  final sCount = r[0];
  sPos = r[1];
  print('String count: $sCount');
  print('Position after count: $sPos');
  
  // Read ALL end offsets first
  final endOffsets = <int>[];
  for (var i = 0; i < sCount; i++) {
    r = readUInt30WithPos(bytes, sPos);
    endOffsets.add(r[0]);
    sPos = r[1];
  }
  
  print('Position after all end offsets: $sPos');
  print('');
  
  // Now read strings - the offsets are cumulative end positions
  // String i starts at startOff and ends at endOffsets[i]
  // startOff for string i+1 = endOffsets[i]
  var stringDataStart = sPos;
  var startOff = 0;
  
  for (var i = 0; i < 100 && i < sCount; i++) {
    final endOff = endOffsets[i];
    final len = endOff - startOff;
    if (len > 0 && stringDataStart + startOff + len <= bytes.length) {
      final strBytes = bytes.sublist(stringDataStart + startOff, stringDataStart + startOff + len);
      try {
        final str = String.fromCharCodes(strBytes);
        // Escape non-printable
        final escaped = str.replaceAll('\n', '\\n').replaceAll('\r', '\\r').replaceAll('\t', '\\t');
        if (escaped.length <= 60) {
          print('$i: "$escaped"');
        } else {
          print('$i: "${escaped.substring(0, 57)}..."');
        }
      } catch (e) {
        print('$i: <binary data, len=$len>');
      }
    } else {
      print('$i: <empty or invalid>');
    }
    startOff = endOff;
  }
}

int readUint32BE(List<int> bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset + 1] << 16) |
         (bytes[offset + 2] << 8) | bytes[offset + 3];
}

int readUInt30(List<int> bytes, int offset) {
  return readUInt30WithPos(bytes, offset)[0];
}

List<int> readUInt30WithPos(List<int> bytes, int offset) {
  final b = bytes[offset];
  if ((b & 0x80) == 0) {
    return [b, offset + 1];
  }
  if ((b & 0x40) == 0) {
    return [((b & 0x3F) << 8) | bytes[offset + 1], offset + 2];
  }
  return [
    ((b & 0x3F) << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3],
    offset + 4
  ];
}
