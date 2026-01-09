import 'dart:io';
import 'dart:typed_data';

void main(List<String> args) {
  final file = File(args.isEmpty ? 'hello.dill' : args[0]);
  final bytes = file.readAsBytesSync();
  final data = ByteData.sublistView(bytes);
  final fileLength = bytes.length;
  
  // Read component index from end
  var offset = fileLength - 4;
  final componentSize = data.getUint32(offset, Endian.big);
  offset -= 4;
  final libraryCount = data.getUint32(offset, Endian.big);
  offset -= 4;
  
  final libraryOffsets = <int>[];
  for (int i = libraryCount; i >= 0; i--) {
    libraryOffsets.insert(0, data.getUint32(offset, Endian.big));
    offset -= 4;
  }
  
  // Read table offsets
  offset -= 4; // mainMethodRef
  offset -= 4; // componentIndexStart
  final stringTableOffset = data.getUint32(offset, Endian.big);
  offset -= 4;
  offset -= 4; // metadataMappings
  offset -= 4; // metadataPayloads
  final canonicalNamesOffset = data.getUint32(offset, Endian.big);
  
  // Read string table
  print('=== String Table ===');
  var strOffset = stringTableOffset;
  
  // String table format: UInt30 count, then UInt30 end offsets, then UTF-8 data
  final strEndOffsetCount = readUInt30FromData(bytes, strOffset);
  strOffset += getUInt30Size(bytes[strOffset]);
  
  final strEndOffsets = <int>[];
  for (int i = 0; i < strEndOffsetCount; i++) {
    final endOffset = readUInt30FromData(bytes, strOffset);
    strOffset += getUInt30Size(bytes[strOffset]);
    strEndOffsets.add(endOffset);
  }
  
  final strDataStart = strOffset;
  final strings = <String>[];
  int prevEnd = 0;
  for (int i = 0; i < strEndOffsetCount; i++) {
    final start = prevEnd;
    final end = strEndOffsets[i];
    if (strDataStart + end <= fileLength) {
      final strBytes = bytes.sublist(strDataStart + start, strDataStart + end);
      strings.add(String.fromCharCodes(strBytes));
    } else {
      strings.add('?');
    }
    prevEnd = end;
  }
  
  print('String count: ${strings.length}');
  print('First 30 strings:');
  for (int i = 0; i < 30 && i < strings.length; i++) {
    var str = strings[i];
    if (str.length > 60) str = '${str.substring(0, 60)}...';
    print('  [$i] "$str"');
  }
  
  // Read canonical names
  print('');
  print('=== Canonical Names ===');
  var cnOffset = canonicalNamesOffset;
  final cnCount = readUInt30FromData(bytes, cnOffset);
  cnOffset += getUInt30Size(bytes[cnOffset]);
  
  print('Canonical name count: $cnCount');
  
  // Find canonical names for libraries
  print('');
  print('Looking for library canonical names:');
  
  // Skip to read canonical names
  final canonicalNames = <(int parent, String name)>[];
  for (int i = 0; i < cnCount; i++) {
    final biasedParentIndex = readUInt30FromData(bytes, cnOffset);
    cnOffset += getUInt30Size(bytes[cnOffset]);
    final nameIndex = readUInt30FromData(bytes, cnOffset);
    cnOffset += getUInt30Size(bytes[cnOffset]);
    
    final parentIndex = biasedParentIndex == 0 ? -1 : biasedParentIndex - 1;
    final name = nameIndex < strings.length ? strings[nameIndex] : '?';
    canonicalNames.add((parentIndex, name));
    
    if (i < 30 || name.contains('hello') || name.contains('main')) {
      print('  [$i] parent=${parentIndex}, name="$name"');
    }
  }
  
  // Now check each library for user code
  print('');
  print('=== Library Details ===');
  for (int libIdx = 0; libIdx < libraryCount; libIdx++) {
    var libOffset = libraryOffsets[libIdx];
    final libSize = libraryOffsets[libIdx + 1] - libraryOffsets[libIdx];
    
    final flags = bytes[libOffset++];
    final versionMajor = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    final versionMinor = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    final canonicalNameIndex = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    final nameIndex = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    final fileUriIndex = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    final problemsLength = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    
    // Skip problems
    for (int i = 0; i < problemsLength; i++) {
      // FileOffset, length, messageText, severity
      for (int j = 0; j < 4; j++) {
        libOffset += getUInt30Size(bytes[libOffset]);
      }
      final contextCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      for (int j = 0; j < contextCount; j++) {
        libOffset += getUInt30Size(bytes[libOffset]);
        libOffset += getUInt30Size(bytes[libOffset]);
        libOffset += getUInt30Size(bytes[libOffset]);
      }
    }
    
    final annotationsCount = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    final dependenciesCount = readUInt30FromData(bytes, libOffset);
    libOffset += getUInt30Size(bytes[libOffset]);
    
    // For small libs, skip dependencies
    if (dependenciesCount == 0) {
      final partsCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      final typedefsCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      final classesCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      final extensionsCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      final extTypeDeclCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      final fieldsCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      final proceduresCount = readUInt30FromData(bytes, libOffset);
      libOffset += getUInt30Size(bytes[libOffset]);
      
      // Get canonical name
      var cnName = canonicalNameIndex < canonicalNames.length 
          ? canonicalNames[canonicalNameIndex].$2 
          : '?';
      var parentIdx = canonicalNameIndex < canonicalNames.length 
          ? canonicalNames[canonicalNameIndex].$1 
          : -1;
      while (parentIdx >= 0 && parentIdx < canonicalNames.length) {
        cnName = '${canonicalNames[parentIdx].$2}::$cnName';
        parentIdx = canonicalNames[parentIdx].$1;
      }
      
      print('Library $libIdx: $cnName');
      print('  size: $libSize bytes, procs: $proceduresCount, classes: $classesCount, fields: $fieldsCount');
    } else {
      var cnName = canonicalNameIndex < canonicalNames.length 
          ? canonicalNames[canonicalNameIndex].$2 
          : '?';
      print('Library $libIdx: canonical name index $canonicalNameIndex ($cnName)');
      print('  size: $libSize bytes, deps: $dependenciesCount (skipping detailed parse)');
    }
  }
}

int readUInt30FromData(List<int> bytes, int offset) {
  var byte = bytes[offset];
  if (byte < 0x80) return byte;
  if (byte < 0xC0) {
    return ((byte & 0x3F) << 8) | bytes[offset + 1];
  }
  return ((byte & 0x3F) << 24) | 
         (bytes[offset + 1] << 16) |
         (bytes[offset + 2] << 8) |
         bytes[offset + 3];
}

int getUInt30Size(int firstByte) {
  if (firstByte < 0x80) return 1;
  if (firstByte < 0xC0) return 2;
  return 4;
}
