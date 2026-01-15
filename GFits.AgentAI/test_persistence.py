import requests
import json
BASE_URL = "http://localhost:8000"
print("=== Testing AI Persistence ===\n")
print("1. Checking initial status...")
response = requests.get(f"{BASE_URL}/status")
initial_status = response.json()
print(f"   Initial vocabulary size: {initial_status['learning']['vectorizer_vocabulary_size']}")
print(f"   Initial training samples: {initial_status['learning']['training_samples']}")
print("\n2. Sending feedback to learn incompatible combinations...")
feedback_data = {
    "userId": "test-user-123",
    "recommendationId": "test-rec-1",
    "rating": 1,
    "feedbackType": "Disliked",
    "comment": "Joggers ne ide uz Elegant shirt",
    "products": [
        {
            "id": "prod-1",
            "name": "Casual Joggers",
            "category": "Pants",
            "styleTags": [{"value": "Casual"}, {"value": "Sporty"}]
        },
        {
            "id": "prod-2",
            "name": "Elegant Shirt",
            "category": "Shirts",
            "styleTags": [{"value": "Elegant"}, {"value": "Formal"}]
        }
    ],
    "preferences": "casual comfortable outfit"
}
response = requests.post(f"{BASE_URL}/learn", json=feedback_data)
learn_result = response.json()
print(f"   Feedback learned. Training samples: {learn_result['training_samples']}")
print("\n3. Checking status after learning...")
response = requests.get(f"{BASE_URL}/status")
after_learn_status = response.json()
print(f"   Vocabulary size after learning: {after_learn_status['learning']['vectorizer_vocabulary_size']}")
print(f"   Training samples after learning: {after_learn_status['learning']['training_samples']}")
import os
print("\n4. Checking persistence files...")
agent_data_dir = "./agent_data"
if os.path.exists(agent_data_dir):
    files = os.listdir(agent_data_dir)
    print(f"   Files in agent_data: {files}")
    for file in files:
        file_path = os.path.join(agent_data_dir, file)
        size = os.path.getsize(file_path)
        print(f"   - {file}: {size} bytes")
else:
    print("   ERROR: agent_data directory not found!")
print("\n=== Test Complete ===")
print("\nNOTE: To verify persistence across restarts:")
print("1. Stop the Python service (Ctrl+C)")
print("2. Restart it with: python main.py")
print("3. Check the status endpoint again")
print("4. Vocabulary size should remain the same!")