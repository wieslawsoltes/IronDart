import 'dart:io';
import 'dart:typed_data';

void main(List<String> args) {
  final file = File(args.isEmpty ? 'hello.dill' : args[0]);
  final bytes = file.readAsBytesSync();
  final data = ByteData.sublistView(bytes);
  final fileLength = bytes.length;
  
  print('File size: $fileLength bytes (0x${fileLength.toRadixString(16)})');
  print('');
  
  // Read from the end of the file
  // Component index structure (from end):
  // - component size (4 bytes)
  // - library count (4 bytes)
  // - library offsets (libraryCount + 1) * 4 bytes
  // - 9 offset fields * 4 bytes each
  
  var offset = fileLength - 4;
  
  final componentSize = data.getUint32(offset, Endian.big);
  print('Component size: $componentSize (0x${componentSize.toRadixString(16)})');
  print('Equals file length: ${componentSize == fileLength}');
  offset -= 4;
  
  final libraryCount = data.getUint32(offset, Endian.big);
  print('Library count: $libraryCount');
  offset -= 4;
  
  // Library offsets (read backwards, libraryCount + 1 entries)
  print('');
  print('Library offsets (reading ${libraryCount + 1} entries backwards):');
  final libraryOffsets = <int>[];
  for (int i = libraryCount; i >= 0; i--) {
    final libOffset = data.getUint32(offset, Endian.big);
    libraryOffsets.insert(0, libOffset);
    print('  Library offset [$i]: $libOffset (0x${libOffset.toRadixString(16)})');
    offset -= 4;
  }
  
  // 9 fixed offset fields (reading backwards)
  print('');
  print('Fixed offset fields (reading backwards):');
  final mainMethodRef = data.getUint32(offset, Endian.big);
  print('  mainMethodReference: $mainMethodRef (0x${mainMethodRef.toRadixString(16)})');
  offset -= 4;
  
  final componentIndexStart = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForStartOfComponentIndex: $componentIndexStart');
  offset -= 4;
  
  final stringTableOffset = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForStringTable: $stringTableOffset');
  offset -= 4;
  
  final metadataMappingsOffset = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForMetadataMappings: $metadataMappingsOffset');
  offset -= 4;
  
  final metadataPayloadsOffset = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForMetadataPayloads: $metadataPayloadsOffset');
  offset -= 4;
  
  final canonicalNamesOffset = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForCanonicalNames: $canonicalNamesOffset');
  offset -= 4;
  
  final constantTableIndexOffset = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForConstantTableIndex: $constantTableIndexOffset');
  offset -= 4;
  
  final constantTableOffset = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForConstantTable: $constantTableOffset');
  offset -= 4;
  
  final sourceTableOffset = data.getUint32(offset, Endian.big);
  print('  binaryOffsetForSourceTable: $sourceTableOffset');
  offset -= 4;
  
  print('');
  print('Index calculation:');
  final numFields = 9 + (libraryCount + 1) + 2;
  print('  Total fields: $numFields');
  print('  Index should start at: ${fileLength - numFields * 4}');
  print('  Actually at offset: $offset');
  
  // Library sizes
  print('');
  print('Library sizes:');
  for (int i = 0; i < libraryCount; i++) {
    final size = libraryOffsets[i + 1] - libraryOffsets[i];
    print('  Library $i: offset ${libraryOffsets[i]}, size $size bytes');
  }
  
  // Check first library
  print('');
  print('=== First library structure ===');
  var libOffset = libraryOffsets[0];
  print('Starting at offset: $libOffset');
  
  final flags = bytes[libOffset++];
  print('  flags: 0x${flags.toRadixString(16)}');
  
  // Read UInt30 helper
  int readUInt30() {
    var byte = bytes[libOffset++];
    if (byte < 0x80) return byte;
    if (byte < 0xC0) {
      return ((byte & 0x3F) << 8) | bytes[libOffset++];
    }
    return ((byte & 0x3F) << 24) | 
           (bytes[libOffset++] << 16) |
           (bytes[libOffset++] << 8) |
           bytes[libOffset++];
  }
  
  final versionMajor = readUInt30();
  final versionMinor = readUInt30();
  print('  language version: $versionMajor.$versionMinor');
  
  final canonicalNameIndex = readUInt30();
  print('  canonical name index: $canonicalNameIndex');
  
  final nameIndex = readUInt30();
  print('  name string index: $nameIndex (0 = null)');
  
  final fileUriIndex = readUInt30();
  print('  file URI index: $fileUriIndex');
  
  final problemsLength = readUInt30();
  print('  problems length: $problemsLength');
  
  // Skip problems
  for (int i = 0; i < problemsLength; i++) {
    readUInt30();
    readUInt30();  
    readUInt30();
    readUInt30();
    final contextCount = readUInt30();
    for (int j = 0; j < contextCount; j++) {
      readUInt30();
      readUInt30();
      readUInt30();
    }
  }
  
  final annotationsCount = readUInt30();
  print('  annotations count: $annotationsCount');
  
  final dependenciesCount = readUInt30();
  print('  dependencies count: $dependenciesCount');
  
  // Skip dependencies for now
  if (dependenciesCount == 0) {
    final partsCount = readUInt30();
    print('  parts count: $partsCount');
    
    final typedefsCount = readUInt30();
    print('  typedefs count: $typedefsCount');
    
    final classesCount = readUInt30();  
    print('  classes count: $classesCount');
    
    final extensionsCount = readUInt30();
    print('  extensions count: $extensionsCount');
    
    final extTypeDeclCount = readUInt30();
    print('  extension type declarations count: $extTypeDeclCount');
    
    final fieldsCount = readUInt30();
    print('  fields count: $fieldsCount');
    
    final proceduresCount = readUInt30();
    print('  procedures count: $proceduresCount');
  } else {
    print('  (has ${dependenciesCount} dependencies - skipping detailed parsing)');
  }
  
  print('');
  print('Parse offset after library header: $libOffset');
}
