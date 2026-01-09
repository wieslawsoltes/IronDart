import 'dart:io';
import 'dart:typed_data';

int readUInt32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | 
         (bytes[offset + 2] << 8) | bytes[offset + 3];
}

int readUInt30(Uint8List bytes, int offset, List<int> newOffset) {
  var b = bytes[offset];
  if ((b & 0x80) == 0) {
    newOffset[0] = offset + 1;
    return b;
  }
  if ((b & 0x40) == 0) {
    newOffset[0] = offset + 2;
    return (b & 0x3F) << 8 | bytes[offset + 1];
  }
  newOffset[0] = offset + 4;
  return (b & 0x3F) << 24 | bytes[offset + 1] << 16 | 
         bytes[offset + 2] << 8 | bytes[offset + 3];
}

void main() {
  var file = File('bin/Debug/net8.0/dart/hello.dill');
  var bytes = file.readAsBytesSync();
  var uint8 = Uint8List.fromList(bytes);
  var length = bytes.length;
  
  // ComponentIndex structure (at end of file, going backwards):
  // - componentFileSize (UInt32) - last 4 bytes
  // - libraryCount (UInt32)
  // - libraryOffsets[libraryCount] (UInt32 each)
  // - sourceTableUsedUriIndex count (UInt32)
  // - sourceTableUsedUriIndex entries (UInt32 each)
  // - sourceTableImportUriIndex count (UInt32)
  // - sourceTableImportUriIndex entries (UInt32 each)
  // - stringOffsets count (UInt32)
  // - stringOffsets entries (UInt32 each)
  // - constantTableIndex (UInt32)
  // - mainMethodReference (UInt32)
  // - compilationModeIndex (UInt32)
  // - nonNullableByDefaultCompiledMode (UInt32)
  // - binaryOffsetForStringTable (UInt32)
  // - binaryOffsetForCanonicalNames (UInt32)
  // - binaryOffsetForMetadataPayloads (UInt32)
  // - binaryOffsetForMetadataMappings (UInt32)
  // - binaryOffsetForSourceTable (UInt32)
  // - binaryOffsetForConstantTable (UInt32)
  // - binaryOffsetForConstantTableIndex (UInt32)

  print('=== Component Index Analysis ===\n');
  
  // Parse backwards
  var pos = length;
  
  // 1. Component file size
  pos -= 4;
  var componentFileSize = readUInt32BE(uint8, pos);
  print('[$pos] Component file size: $componentFileSize');
  
  // 2. Library count
  pos -= 4;
  var libraryCount = readUInt32BE(uint8, pos);
  print('[$pos] Library count: $libraryCount');
  
  // 3. Library offsets
  pos -= libraryCount * 4;
  print('[$pos] Library offsets start');
  var libraryOffsets = <int>[];
  for (int i = 0; i < libraryCount; i++) {
    libraryOffsets.add(readUInt32BE(uint8, pos + i * 4));
  }
  print('  First: ${libraryOffsets.first}, Last: ${libraryOffsets.last}');
  
  // 4. Source table used URI index count
  pos -= 4;
  var sourceUsedCount = readUInt32BE(uint8, pos);
  print('[$pos] Source used URI count: $sourceUsedCount');
  
  // Skip source used URIs
  pos -= sourceUsedCount * 4;
  
  // 5. Source table import URI index count
  pos -= 4;
  var sourceImportCount = readUInt32BE(uint8, pos);
  print('[$pos] Source import URI count: $sourceImportCount');
  
  // Skip source import URIs
  pos -= sourceImportCount * 4;
  
  // Now we should have fixed offsets
  print('\n=== Fixed Index Offsets ===');
  
  pos -= 4;
  var binaryOffsetForConstantTableIndex = readUInt32BE(uint8, pos);
  print('[$pos] binaryOffsetForConstantTableIndex: $binaryOffsetForConstantTableIndex');
  
  pos -= 4;
  var binaryOffsetForConstantTable = readUInt32BE(uint8, pos);
  print('[$pos] binaryOffsetForConstantTable: $binaryOffsetForConstantTable');
  
  pos -= 4;
  var binaryOffsetForSourceTable = readUInt32BE(uint8, pos);
  print('[$pos] binaryOffsetForSourceTable: $binaryOffsetForSourceTable');
  
  pos -= 4;
  var binaryOffsetForMetadataMappings = readUInt32BE(uint8, pos);
  print('[$pos] binaryOffsetForMetadataMappings: $binaryOffsetForMetadataMappings');
  
  pos -= 4;
  var binaryOffsetForMetadataPayloads = readUInt32BE(uint8, pos);
  print('[$pos] binaryOffsetForMetadataPayloads: $binaryOffsetForMetadataPayloads');
  
  pos -= 4;
  var binaryOffsetForCanonicalNames = readUInt32BE(uint8, pos);
  print('[$pos] binaryOffsetForCanonicalNames: $binaryOffsetForCanonicalNames');
  
  pos -= 4;
  var binaryOffsetForStringTable = readUInt32BE(uint8, pos);
  print('[$pos] binaryOffsetForStringTable: $binaryOffsetForStringTable');
  
  // Additional fields
  pos -= 4;
  var nonNullableMode = readUInt32BE(uint8, pos);
  print('[$pos] nonNullableMode: $nonNullableMode');
  
  pos -= 4;
  var compilationModeIndex = readUInt32BE(uint8, pos);
  print('[$pos] compilationModeIndex: $compilationModeIndex');
  
  pos -= 4;
  var mainMethodReference = readUInt32BE(uint8, pos);
  print('[$pos] mainMethodReference: 0x${mainMethodReference.toRadixString(16)}');
  
  pos -= 4;
  var constantTableIndex = readUInt32BE(uint8, pos);
  print('[$pos] constantTableIndex: $constantTableIndex');
  
  // String offsets count
  pos -= 4;
  var stringOffsetsCount = readUInt32BE(uint8, pos);
  print('[$pos] stringOffsetsCount: $stringOffsetsCount');
  
  // Now read the string table
  print('\n=== String Table Analysis ===');
  print('String table offset: $binaryOffsetForStringTable');
  
  // Read first few strings
  var strPos = [binaryOffsetForStringTable];
  var stringCount = readUInt30(uint8, strPos[0], strPos);
  print('String count: $stringCount');
  
  // Read first 10 strings
  print('\nFirst 10 strings:');
  for (int i = 0; i < 10 && i < stringCount; i++) {
    var strLen = readUInt30(uint8, strPos[0], strPos);
    var str = String.fromCharCodes(bytes.sublist(strPos[0], strPos[0] + strLen));
    print('  [$i] (len=$strLen): "${str.length > 60 ? str.substring(0, 60) + "..." : str}"');
    strPos[0] += strLen;
  }
  
  // Find user library (our hello.dart)
  print('\n=== User Library (Library 20) ===');
  var userLibOffset = libraryOffsets[20];
  print('Offset: $userLibOffset');
  
  // Parse library header
  var libPos = [userLibOffset];
  var flags = bytes[libPos[0]];
  libPos[0]++;
  print('Flags: 0x${flags.toRadixString(16)}');
  
  // Language version (major, minor as UInt30)
  var langMajor = readUInt30(uint8, libPos[0], libPos);
  var langMinor = readUInt30(uint8, libPos[0], libPos);
  print('Language version: $langMajor.$langMinor');
  
  // Canonical name reference
  var canonicalNameRef = readUInt30(uint8, libPos[0], libPos);
  print('Canonical name ref: $canonicalNameRef');
  
  // Library name (string reference)
  var libraryName = readUInt30(uint8, libPos[0], libPos);
  print('Library name ref: $libraryName');
  
  // Problems offset
  var problemsOffset = readUInt30(uint8, libPos[0], libPos);
  print('Problems offset: $problemsOffset');
  
  // Annotations list length
  var annotationsLen = readUInt30(uint8, libPos[0], libPos);
  print('Annotations count: $annotationsLen');
  
  // Skip annotations
  // For now just skip (annotations can be complex)
  
  // Dependencies count
  var dependenciesCount = readUInt30(uint8, libPos[0], libPos);
  print('Dependencies count: $dependenciesCount');
  
  // Skip dependencies (each has flags, canonicalName, name, combinators)
  for (int i = 0; i < dependenciesCount; i++) {
    var depFlags = bytes[libPos[0]];
    libPos[0]++;
    var depCanonName = readUInt30(uint8, libPos[0], libPos);
    var depName = readUInt30(uint8, libPos[0], libPos);
    var combCount = readUInt30(uint8, libPos[0], libPos);
    for (int j = 0; j < combCount; j++) {
      var combIsShow = bytes[libPos[0]]; libPos[0]++;
      var combNames = readUInt30(uint8, libPos[0], libPos);
      for (int k = 0; k < combNames; k++) {
        readUInt30(uint8, libPos[0], libPos);
      }
    }
    readUInt30(uint8, libPos[0], libPos); // target file uri
  }
  
  // Additional exports
  var additionalExports = readUInt30(uint8, libPos[0], libPos);
  print('Additional exports count: $additionalExports');
  
  // Parts count
  var partsCount = readUInt30(uint8, libPos[0], libPos);
  print('Parts count: $partsCount');
  
  // Typedefs count
  var typedefsCount = readUInt30(uint8, libPos[0], libPos);
  print('Typedefs count: $typedefsCount');
  
  // Classes count
  var classesCount = readUInt30(uint8, libPos[0], libPos);
  print('Classes count: $classesCount');
  
  // Extensions count
  var extensionsCount = readUInt30(uint8, libPos[0], libPos);
  print('Extensions count: $extensionsCount');
  
  // Extension type declarations count
  var extTypeCount = readUInt30(uint8, libPos[0], libPos);
  print('Extension types count: $extTypeCount');
  
  // Top-level fields count
  var fieldsCount = readUInt30(uint8, libPos[0], libPos);
  print('Fields count: $fieldsCount');
  
  // Procedures count
  var proceduresCount = readUInt30(uint8, libPos[0], libPos);
  print('Procedures count: $proceduresCount');
  
  print('\nCurrent parse position: ${libPos[0]}');
  print('Bytes: ${bytes.sublist(libPos[0], libPos[0] + 30).map((b) => b.toRadixString(16).padLeft(2, '0')).join(' ')}');
}
