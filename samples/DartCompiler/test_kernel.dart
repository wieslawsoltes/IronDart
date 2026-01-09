import 'dart:io';

void main() async {
  final file = File('bin/Debug/net8.0/dart/hello.dill');
  final bytes = file.readAsBytesSync();
  
  // Read component index
  final fileLength = bytes.length;
  final componentFileSize = readUint32BE(bytes, fileLength - 4);
  final libraryCount = readUint32BE(bytes, fileLength - 8);
  
  print('File size: $fileLength');
  print('Component size: $componentFileSize');
  print('Library count: $libraryCount');
  
  // Calculate index start
  final numFields = 9 + (libraryCount + 1) + 2;
  final indexStart = fileLength - numFields * 4;
  
  var offset = indexStart;
  final binaryOffsetForSourceTable = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForConstantTable = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForConstantTableIndex = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForCanonicalNames = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForMetadataPayloads = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForMetadataMappings = readUint32BE(bytes, offset); offset += 4;
  final binaryOffsetForStringTable = readUint32BE(bytes, offset); offset += 4;
  
  print('');
  print('String table offset: $binaryOffsetForStringTable');
  print('Canonical names offset: $binaryOffsetForCanonicalNames');
  
  // Read string table
  var pos = binaryOffsetForStringTable;
  var r = readUInt30(bytes, pos);
  final stringCount = r[0];
  pos = r[1];
  print('');
  print('String count: $stringCount');
  
  // Read end offsets
  final endOffsets = <int>[];
  for (var i = 0; i < stringCount; i++) {
    r = readUInt30(bytes, pos);
    endOffsets.add(r[0]);
    pos = r[1];
  }
  
  // Read strings
  final stringDataStart = pos;
  final strings = <String>[];
  var startOff = 0;
  for (var i = 0; i < stringCount; i++) {
    final len = endOffsets[i] - startOff;
    final strBytes = bytes.sublist(stringDataStart + startOff, stringDataStart + startOff + len);
    strings.add(String.fromCharCodes(strBytes));
    startOff = endOffsets[i];
  }
  
  print('First 10 strings: ${strings.take(10).toList()}');
  
  // Read canonical names
  pos = binaryOffsetForCanonicalNames;
  r = readUInt30(bytes, pos);
  final canonicalCount = r[0];
  pos = r[1];
  print('');
  print('Canonical name count: $canonicalCount');
  
  // Read first 20 canonical names
  for (var i = 0; i < canonicalCount && i < 20; i++) {
    r = readUInt30(bytes, pos);
    final biasedParent = r[0];
    pos = r[1];
    
    r = readUInt30(bytes, pos);
    final nameIndex = r[0];
    pos = r[1];
    
    final name = nameIndex < strings.length ? strings[nameIndex] : '<invalid>';
    print('  $i: parent=${biasedParent > 0 ? biasedParent - 1 : "root"}, name="$name"');
  }
}

int readUint32BE(List<int> bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset + 1] << 16) |
         (bytes[offset + 2] << 8) | bytes[offset + 3];
}

List<int> readUInt30(List<int> bytes, int offset) {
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
