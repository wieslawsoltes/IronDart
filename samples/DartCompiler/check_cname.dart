import 'dart:io';

void main() {
  final bytes = File('bin/Debug/net8.0/dart/hello.dill').readAsBytesSync();
  final fileLength = bytes.length;
  
  // Get offsets
  final numFields = 9 + (21 + 1) + 2;
  final indexStart = fileLength - numFields * 4;
  var offset = indexStart + 12; // Skip to canonical names offset
  final binaryOffsetForCanonicalNames = readUint32BE(bytes, offset);
  offset = indexStart + 24; // Skip to string table offset
  final binaryOffsetForStringTable = readUint32BE(bytes, offset);
  
  // Read strings
  var pos = binaryOffsetForStringTable;
  var r = readUInt30(bytes, pos);
  final stringCount = r[0];
  pos = r[1];
  
  final endOffsets = <int>[];
  for (var i = 0; i < stringCount; i++) {
    r = readUInt30(bytes, pos);
    endOffsets.add(r[0]);
    pos = r[1];
  }
  
  final stringDataStart = pos;
  final strings = <String>[];
  var startOff = 0;
  for (var i = 0; i < stringCount; i++) {
    final len = endOffsets[i] - startOff;
    final strBytes = bytes.sublist(stringDataStart + startOff, stringDataStart + startOff + len);
    strings.add(String.fromCharCodes(strBytes));
    startOff = endOffsets[i];
  }
  
  // Read canonical names and build tree
  pos = binaryOffsetForCanonicalNames;
  r = readUInt30(bytes, pos);
  final canonicalCount = r[0];
  pos = r[1];
  
  final canonicalNames = <CanonicalName>[];
  
  for (var i = 0; i < canonicalCount; i++) {
    r = readUInt30(bytes, pos);
    final biasedParent = r[0];
    pos = r[1];
    
    r = readUInt30(bytes, pos);
    final nameIndex = r[0];
    pos = r[1];
    
    CanonicalName? parent;
    if (biasedParent > 0) {
      parent = canonicalNames[biasedParent - 1];
    }
    
    final name = nameIndex < strings.length ? strings[nameIndex] : '<invalid>';
    canonicalNames.add(CanonicalName(parent, name));
  }
  
  // Now let's see what canonical name index 1 gives us
  print('Canonical name at index 0: ${canonicalNames[0].fullName}');
  print('Canonical name at index 1: ${canonicalNames[1].fullName}');
  print('Canonical name at index 2: ${canonicalNames[2].fullName}');
  print('');
  
  // The library file URI
  print('Library 0 at bytes 19-724');
  print('Canonical name index from library: 1');
  print('So library imports from: ${canonicalNames[1].fullName}');
}

class CanonicalName {
  final CanonicalName? parent;
  final String name;
  
  CanonicalName(this.parent, this.name);
  
  String get fullName {
    if (parent == null) return name;
    final parentName = parent!.fullName;
    if (parentName.isEmpty) return name;
    return '$parentName::$name';
  }
}

int readUint32BE(List<int> bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset + 1] << 16) |
         (bytes[offset + 2] << 8) | bytes[offset + 3];
}

List<int> readUInt30(List<int> bytes, int offset) {
  final b = bytes[offset];
  if ((b & 0x80) == 0) return [b, offset + 1];
  if ((b & 0x40) == 0) return [((b & 0x3F) << 8) | bytes[offset + 1], offset + 2];
  return [((b & 0x3F) << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3], offset + 4];
}
