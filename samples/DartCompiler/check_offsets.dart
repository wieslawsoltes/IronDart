import 'dart:io';
import 'dart:typed_data';

void main(List<String> args) {
  final file = File(args.isEmpty ? 'hello.dill' : args[0]);
  final bytes = file.readAsBytesSync();
  final data = ByteData.sublistView(bytes);
  final fileLength = bytes.length;
  
  print('File size: $fileLength bytes');
  print('');
  
  // Read component index from end of file
  // Last 4 bytes: library count
  // Then: library offsets (libraryCount + 1 entries)
  // Then: various table offsets
  
  // Start from the end to find the component index
  var offset = fileLength - 4;
  
  // Library count
  final libraryCount = data.getUint32(offset, Endian.big);
  print('Library count: $libraryCount');
  offset -= 4;
  
  // Read library offsets (libraryCount + 1 entries, reversed)
  final libraryOffsets = <int>[];
  for (int i = 0; i <= libraryCount; i++) {
    libraryOffsets.insert(0, data.getUint32(offset, Endian.big));
    offset -= 4;
  }
  
  print('');
  print('Library offsets:');
  for (int i = 0; i < libraryOffsets.length; i++) {
    var size = i < libraryOffsets.length - 1 
        ? libraryOffsets[i + 1] - libraryOffsets[i]
        : 0;
    print('  [$i] offset: ${libraryOffsets[i]}, size: $size bytes');
  }
  
  // Read some other component index entries
  // metadata mapping count
  final metadataMappingCount = data.getUint32(offset, Endian.big);
  print('');
  print('Metadata mapping count: $metadataMappingCount');
  offset -= 4;
  
  // Skip metadata mappings (2 entries each)
  for (int i = 0; i < metadataMappingCount; i++) {
    offset -= 8;
  }
  
  // String table offset
  final stringTableOffset = data.getUint32(offset, Endian.big);
  print('String table offset: $stringTableOffset');
  offset -= 4;
  
  // Canonical names offset  
  final canonicalNamesOffset = data.getUint32(offset, Endian.big);
  print('Canonical names offset: $canonicalNamesOffset');
  offset -= 4;
  
  // Source table offset
  final sourceTableOffset = data.getUint32(offset, Endian.big);
  print('Source table offset: $sourceTableOffset');
  offset -= 4;
  
  // Constant table offset
  final constantTableOffset = data.getUint32(offset, Endian.big);
  print('Constant table offset: $constantTableOffset');
  
  print('');
  print('=== First library structure ===');
  
  // Check the first library (user code)
  final lib0Start = libraryOffsets[0];
  print('Library 0 starts at offset: $lib0Start');
  
  // Read library header
  var libOffset = lib0Start;
  final flags = bytes[libOffset++];
  print('  flags: 0x${flags.toRadixString(16)}');
  
  // Read UInt30 for language version major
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
  
  // Skip problems (simplified - just count bytes)
  // Each problem has various fields...
  
  final annotationsCount = readUInt30();
  print('  annotations count: $annotationsCount');
  
  final dependenciesCount = readUInt30();
  print('  dependencies count: $dependenciesCount');
  
  final partsCount = readUInt30();
  print('  parts count: $partsCount');
  
  final typedefsCount = readUInt30();
  print('  typedefs count: $typedefsCount');
  
  final classesCount = readUInt30();
  print('  classes count: $classesCount');
  
  final extensionsCount = readUInt30();
  print('  extensions count: $extensionsCount');
  
  final fieldsCount = readUInt30();
  print('  fields count: $fieldsCount');
  
  final proceduresCount = readUInt30();
  print('  procedures count: $proceduresCount');
  
  print('');
  print('Current parse offset: $libOffset');
  print('Library 0 size: ${libraryOffsets[1] - lib0Start} bytes');
}
