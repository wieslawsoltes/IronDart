import 'dart:io';

void main(List<String> args) {
  final file = File(args.isEmpty ? 'hello.dill' : args[0]);
  final bytes = file.readAsBytesSync();
  
  // Library 0 starts at offset 19
  var offset = 19;
  
  print('=== Parsing Library 0 byte by byte ===');
  print('Starting offset: $offset');
  
  // flags (1 byte)
  final flags = bytes[offset++];
  print('flags: 0x${flags.toRadixString(16)} (offset ${offset-1})');
  
  // language version (2 UInt30s)
  final vMajor = readUInt30(bytes, offset);
  final vMajorSize = getUInt30Size(bytes[offset]);
  offset += vMajorSize;
  final vMinor = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('language version: $vMajor.$vMinor');
  
  // canonical name index
  final cnIdx = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('canonical name index: $cnIdx');
  
  // name string index
  final nameIdx = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('name string index: $nameIdx');
  
  // file URI index
  final fileUriIdx = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('file URI index: $fileUriIdx');
  
  // problems length
  final problemsLen = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('problems length: $problemsLen');
  
  // annotations count
  final annotsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('annotations count: $annotsCount');
  
  // dependencies count
  final depsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('dependencies count: $depsCount');
  
  // additionalExports (LibraryDependency has additionalExports after deps)
  final additionalExportsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('additional exports count: $additionalExportsCount');
  
  // parts count
  final partsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('parts count: $partsCount');
  
  // typedefs count
  final typedefsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('typedefs count: $typedefsCount');
  
  // classes count
  final classesCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('classes count: $classesCount');
  
  // extensions count
  final extensionsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('extensions count: $extensionsCount');
  
  // extension type declarations count (added in newer Dart)
  final extTypeDeclsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('extension type declarations count: $extTypeDeclsCount');
  
  // fields count
  final fieldsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('fields count: $fieldsCount');
  
  // procedures count
  final procsCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('procedures count: $procsCount');
  
  print('');
  print('Final offset: $offset (library 0 ends at ${19 + 87} = 106)');
  print('Remaining bytes in library: ${106 - offset}');
  
  if (procsCount > 0) {
    print('');
    print('=== Parsing Procedure 0 ===');
    print('Remaining bytes from offset $offset:');
    for (int i = 0; i < 40 && offset + i < bytes.length; i++) {
      print('  [$i] offset ${offset + i}: 0x${bytes[offset + i].toRadixString(16).padLeft(2, '0')} (${bytes[offset + i]})');
    }
    
    // Procedure format:
    // tag (1 byte) = 0x06 for Procedure
    final tag = bytes[offset++];
    print('');
    print('tag: 0x${tag.toRadixString(16)} (0x06 = Procedure)');
    
    if (tag == 0x06) {
      // canonical name reference (biased - 0 means none)
      final procCnRef = readUInt30(bytes, offset);
      offset += getUInt30Size(bytes[offset]);
      final procCnIdx = procCnRef == 0 ? -1 : procCnRef - 1;
      print('procedure canonical name reference: $procCnRef (index: $procCnIdx)');
      
      // file URI index
      final procFileUri = readUInt30(bytes, offset);
      offset += getUInt30Size(bytes[offset]);
      print('procedure file URI index: $procFileUri');
      
      // file start offset
      final startOffset = readUInt30(bytes, offset);
      offset += getUInt30Size(bytes[offset]);
      print('file start offset: $startOffset');
      
      // file end offset  
      final endOffset = readUInt30(bytes, offset);
      offset += getUInt30Size(bytes[offset]);
      print('file end offset: $endOffset');
      
      // kind and flags (combined byte)
      final kindAndFlags = bytes[offset++];
      final kind = kindAndFlags & 0x0F;
      final procFlags = kindAndFlags >> 4;
      print('kind: $kind (0=Method, 1=Getter, 2=Setter, 3=Operator, 4=Factory), flags: 0x${procFlags.toRadixString(16)}');
      
      // name index
      final procNameIdx = readUInt30(bytes, offset);
      offset += getUInt30Size(bytes[offset]);
      print('procedure name index: $procNameIdx (1="main")');
      
      // annotations count
      final procAnnots = readUInt30(bytes, offset);
      offset += getUInt30Size(bytes[offset]);
      print('procedure annotations count: $procAnnots');
      
      // stubKind
      final stubKind = bytes[offset++];
      print('stub kind: $stubKind');
      
      // function node or nothing if external
      print('');
      print('Current offset: $offset');
    }
  }
}

int readUInt30(List<int> bytes, int offset) {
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
