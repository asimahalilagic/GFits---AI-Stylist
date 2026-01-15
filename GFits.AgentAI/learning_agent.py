import random
import re
import numpy as np
import json
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.metrics.pairwise import cosine_similarity
from collections import defaultdict

class LearningAgent:

    def __init__(self):
        self.knowledge_base = []
        self.vectorizer = TfidfVectorizer(max_features=5000, ngram_range=(1, 2))
        self.training_dataset = []
        self.user_preferences = defaultdict(dict)
        self.learned_patterns = {}
        self.training_samples_count = 0

        self.base_knowledge = [
            "casual weekend relaxed comfort",
            "formal work meeting professional elegant",
            "dark edgy bold modern black",
            "minimalist clean simple white beige",
            "sporty energetic active performance"
        ]
        self._fit_vectorizer()

    def _fit_vectorizer(self):

        all_text = self.base_knowledge.copy()
        for sample in self.training_dataset:
            if 'preferences' in sample:
                all_text.append(sample['preferences'])
            if 'product_features' in sample:
                all_text.extend(sample['product_features'])

        if all_text:
            self.vectorizer.fit(all_text)
        else:
            self.vectorizer.fit(self.base_knowledge)

    def think(self, request_preferences, products, seed_product_id=None):

        if not products:
            return [], 0

        req_vec = self.vectorizer.transform([request_preferences])

        seed_category = None
        seed_styles = []
        if seed_product_id:
            seed_item = next((p for p in products if p['id'] == seed_product_id), None)
            if seed_item:
                seed_category = seed_item.get('category', '').lower()
                if 'styleTags' in seed_item:
                    seed_styles = [t.get('value', '').lower() for t in seed_item['styleTags']]

        prod_descriptions = []
        for p in products:
            desc = f"{p.get('name', '')} {p.get('category', '')} "
            if 'styleTags' in p:
                desc += " ".join([t.get('value', '') for t in p['styleTags']])
            prod_descriptions.append(desc.lower())

        prod_vecs = self.vectorizer.transform(prod_descriptions)

        similarities = cosine_similarity(req_vec, prod_vecs).flatten()

        if seed_category:
            seed_name = seed_item.get('name', '').lower() if seed_item else ''
            seed_name_words = seed_name.split() if seed_name else []

            for i, p in enumerate(products):
                product_category = p.get('category', '').lower()
                product_name = p.get('name', '').lower()
                product_name_words = product_name.split()
                product_styles = []
                if 'styleTags' in p:
                    product_styles = [t.get('value', '').lower() for t in p['styleTags']]

                incompatible = False
                if 'incompatible_combinations' in self.learned_patterns:
                    incompatible_combos = self.learned_patterns['incompatible_combinations']

                    pair_cat = tuple(sorted([seed_category, product_category]))
                    if pair_cat in incompatible_combos:
                        incompatible = True
                        print(f"  [REAL-TIME] Penalizing incompatible category pair: {pair_cat}")

                    for seed_style in seed_styles:
                        for prod_style in product_styles:
                            pair_style = tuple(sorted([seed_style, prod_style]))
                            if pair_style in incompatible_combos:
                                incompatible = True
                                print(f"  [REAL-TIME] Penalizing incompatible style pair: {pair_style}")

                    for seed_word in seed_name_words:
                        if len(seed_word) > 3:
                            for prod_word in product_name_words:
                                if len(prod_word) > 3:
                                    pair_name = tuple(sorted([seed_word, prod_word]))
                                    if pair_name in incompatible_combos:
                                        incompatible = True
                                        print(f"  [REAL-TIME] Penalizing incompatible name pair: {pair_name}")

                    if seed_name and product_name:
                        seed_keywords = [w for w in seed_name_words if len(w) > 3]
                        prod_keywords = [w for w in product_name_words if len(w) > 3]
                        for sk in seed_keywords:
                            for pk in prod_keywords:
                                pair_full = tuple(sorted([sk, pk]))
                                if pair_full in incompatible_combos:
                                    incompatible = True
                                    print(f"  [REAL-TIME] Penalizing incompatible keyword pair: {pair_full}")

                if incompatible:
                    similarities[i] -= 1.0
                    print(f"  [REAL-TIME] Excluding product {product_name} due to incompatible combination with {seed_name}")
                elif product_category != seed_category:
                    similarities[i] += 0.2

                if p['id'] == seed_product_id:
                    similarities[i] = -1.0

        top_indices = np.argsort(similarities)[-3:][::-1]

        recommendations = [products[i] for i in top_indices if similarities[i] > 0]

        if not recommendations:
            pool = [p for p in products if p['id'] != seed_product_id]
            recommendations = random.sample(pool, min(3, len(pool))) if pool else []
            score = 30
        else:
            score = int(np.mean([similarities[i] for i in top_indices if similarities[i] > 0]) * 100)
            score = max(score, 50)

        return [p['id'] for p in recommendations], score

    def learn(self, feedback_data):

        if not feedback_data:
            return

        print(f"Agent Learning: Processing feedback for user {feedback_data.get('userId', 'unknown')}")

        training_sample = {
            'userId': feedback_data.get('userId'),
            'preferences': feedback_data.get('preferences', ''),
            'products': feedback_data.get('products', []),
            'rating': feedback_data.get('rating', 3),
            'feedbackType': feedback_data.get('feedbackType', 'Liked'),
            'timestamp': feedback_data.get('timestamp')
        }

        self.training_dataset.append(training_sample)
        self.training_samples_count += 1

        product_features = []
        for product in feedback_data.get('products', []):
            desc = f"{product.get('name', '')} {product.get('category', '')} "
            if 'styleTags' in product:
                desc += " ".join([t.get('value', '') for t in product['styleTags']])
            product_features.append(desc.lower())

        user_id = feedback_data.get('userId')
        rating = feedback_data.get('rating', 3)
        feedback_type = feedback_data.get('feedbackType', 'Liked')
        comment = feedback_data.get('comment', '').lower()

        incompatible_pairs = []
        compatible_pairs = []

        if rating <= 2 or feedback_type == 'Disliked':
            incompatible_pairs = self._extract_incompatible_combinations(comment, feedback_data.get('products', []))
        elif rating >= 4 or feedback_type == 'Liked':
            compatible_pairs = self._extract_compatible_combinations(comment, feedback_data.get('products', []))

        if rating >= 4 or feedback_type == 'Liked':
            if user_id:
                if 'liked_products' not in self.user_preferences[user_id]:
                    self.user_preferences[user_id]['liked_products'] = []
                self.user_preferences[user_id]['liked_products'].extend(product_features)

                style_tags = []
                for product in feedback_data.get('products', []):
                    if 'styleTags' in product:
                        style_tags.extend([t.get('value', '') for t in product['styleTags']])

                if 'preferred_styles' not in self.user_preferences[user_id]:
                    self.user_preferences[user_id]['preferred_styles'] = []
                self.user_preferences[user_id]['preferred_styles'].extend(style_tags)

                if compatible_pairs:
                    if 'compatible_combinations' not in self.user_preferences[user_id]:
                        self.user_preferences[user_id]['compatible_combinations'] = []
                    for pair in compatible_pairs:
                        if pair not in self.user_preferences[user_id]['compatible_combinations']:
                            self.user_preferences[user_id]['compatible_combinations'].append(pair)
                            print(f"  Learned compatible combination: {pair}")
        elif rating <= 2 or feedback_type == 'Disliked':
            print(f"[LEARN] Learning from negative feedback: rating={rating}, type={feedback_type}")
            print(f"[LEARN] Comment: {comment}")
            print(f"[LEARN] Products: {[p.get('name', '') for p in feedback_data.get('products', [])]}")

            product_categories = [p.get('category', '').lower() for p in feedback_data.get('products', [])]
            product_styles = []
            product_names = []
            for product in feedback_data.get('products', []):
                product_names.append(product.get('name', '').lower())
                if 'styleTags' in product:
                    product_styles.extend([t.get('value', '').lower() for t in product['styleTags']])

            print(f"[LEARN] Extracted categories: {product_categories}")
            print(f"[LEARN] Extracted styles: {product_styles}")
            print(f"[LEARN] Extracted names: {product_names}")
            print(f"[LEARN] Extracted incompatible pairs from comment: {incompatible_pairs}")

            if 'incompatible_combinations' not in self.learned_patterns:
                self.learned_patterns['incompatible_combinations'] = []

            for i, cat1 in enumerate(product_categories):
                for cat2 in product_categories[i+1:]:
                    if cat1 and cat2 and cat1 != cat2:
                        pair = tuple(sorted([cat1, cat2]))
                        if pair not in self.learned_patterns['incompatible_combinations']:
                            self.learned_patterns['incompatible_combinations'].append(pair)
                            print(f"[LEARN] ✓ Learned incompatible category pair: {pair}")

            for pair in incompatible_pairs:
                if pair not in self.learned_patterns['incompatible_combinations']:
                    self.learned_patterns['incompatible_combinations'].append(pair)
                    print(f"[LEARN] ✓ Learned incompatible combination from comment: {pair}")

            for name in product_names:
                name_words = name.split()
                for word in name_words:
                    if len(word) > 3:
                        if word in comment:
                            comment_words = comment.split()
                            for comment_word in comment_words:
                                if len(comment_word) > 3 and comment_word != word:
                                    word_index = comment.find(word)
                                    comment_word_index = comment.find(comment_word)
                                    if word_index != -1 and comment_word_index != -1:
                                        negative_phrases = ['ne ide', 'doesn\'t go', 'not go', 'incompatible', 'doesn\'t match']
                                        segment = comment[min(word_index, comment_word_index):max(word_index, comment_word_index)]
                                        if any(neg in segment for neg in negative_phrases):
                                            pair = tuple(sorted([word, comment_word]))
                                            if pair not in self.learned_patterns['incompatible_combinations']:
                                                self.learned_patterns['incompatible_combinations'].append(pair)
                                                print(f"[LEARN] ✓ Learned incompatible name pair from comment: {pair}")

            print(f"[LEARN] Total incompatible combinations learned: {len(self.learned_patterns['incompatible_combinations'])}")
            print(f"[LEARN] All incompatible combinations: {self.learned_patterns['incompatible_combinations']}")

        if self.training_samples_count % 10 == 0:
            print(f"Retraining vectorizer with {self.training_samples_count} samples")
            self._fit_vectorizer()

    def _extract_incompatible_combinations(self, comment, products):

        if not comment:
            return []

        incompatible_pairs = []
        comment_lower = comment.lower()

        bhs_patterns = [
            r'(\w+)\s+ne\s+ide\s+(?:uz|sa|s)\s+(\w+)',
            r'(\w+)\s+i\s+(\w+)\s+ne\s+idu\s+(?:zajedno|skupa)',
            r'(\w+)\s+se\s+ne\s+slaze\s+(?:sa|s)\s+(\w+)',
            r'(\w+)\s+ne\s+pasuje\s+(?:uz|sa|s)\s+(\w+)',
            r'(\w+)\s+ne\s+odgovara\s+(?:uz|sa|s)\s+(\w+)',
        ]

        en_patterns = [
            r'(\w+)\s+(?:doesn\'?t|does\s+not)\s+go\s+with\s+(\w+)',
            r'(\w+)\s+and\s+(\w+)\s+(?:don\'?t|do\s+not)\s+(?:go|match)',
            r'(\w+)\s+(?:doesn\'?t|does\s+not)\s+match\s+with\s+(\w+)',
            r'(\w+)\s+is\s+incompatible\s+with\s+(\w+)',
            r'(\w+)\s+and\s+(\w+)\s+are\s+incompatible',
        ]

        universal_patterns = [
            r'(\w+)\s+(?:ne\s+ide|doesn\'?t\s+go|not\s+go|incompatible|doesn\'?t\s+match)\s+(?:uz|with|and|sa|s)\s+(\w+)',
            r'(\w+)\s+(?:and|i)\s+(\w+)\s+(?:don\'?t|ne)\s+(?:go|ide|match|idu)',
        ]

        all_patterns = bhs_patterns + en_patterns + universal_patterns

        for pattern in all_patterns:
            matches = re.finditer(pattern, comment_lower)
            for match in matches:
                item1 = match.group(1).strip()
                item2 = match.group(2).strip()
                if item1 and item2 and len(item1) > 2 and len(item2) > 2:
                    incompatible_pairs.append(tuple(sorted([item1, item2])))

        product_names = [p.get('name', '').lower() for p in products]
        product_categories = [p.get('category', '').lower() for p in products]
        product_styles = []
        for p in products:
            if 'styleTags' in p:
                product_styles.extend([t.get('value', '').lower() for t in p['styleTags']])

        negative_phrases = [
            'ne ide', 'ne idu', 'ne slaže', 'ne pašuje', 'ne odgovara', 'ne pristaje',
            'loše', 'pogrešno', 'nije dobro', 'ne valja',
            "doesn't go", 'not go', 'incompatible', "doesn't match", 'bad', 'wrong',
            'not good', "doesn't work", 'clash',
            'ne može', 'cannot', "can't", 'ne treba', "shouldn't"
        ]

        for neg_phrase in negative_phrases:
            if neg_phrase in comment_lower:
                mentioned_items = []

                for name in product_names:
                    name_words = name.split()
                    for word in name_words:
                        if len(word) > 3 and word in comment_lower:
                            mentioned_items.append(word)
                    if name in comment_lower:
                        mentioned_items.append(name)

                for cat in product_categories:
                    if cat in comment_lower:
                        mentioned_items.append(cat)

                for style in product_styles:
                    if style in comment_lower:
                        mentioned_items.append(style)

                capitalized_phrases = re.findall(r'\b[A-Z][a-z]+(?:\s+[A-Z][a-z]+)*\b', comment)
                for phrase in capitalized_phrases:
                    phrase_lower = phrase.lower()
                    if phrase_lower not in ['ne', 'uz', 'sa', 's', 'i', 'and', 'with', 'the', 'a', 'an', 'doesn', 'don', 'not', 'go', 'match', 'ide', 'idu']:
                        mentioned_items.append(phrase_lower)
                        phrase_words = phrase_lower.split()
                        for word in phrase_words:
                            if len(word) > 3:
                                mentioned_items.append(word)

                mentioned_items = list(set(mentioned_items))
                for i, item1 in enumerate(mentioned_items):
                    for item2 in mentioned_items[i+1:]:
                        if item1 != item2 and len(item1) > 2 and len(item2) > 2:
                            incompatible_pairs.append(tuple(sorted([item1, item2])))

        keyword_pairs = [
            ('jogger', 'elegant'), ('jogger', 'formal'), ('jogger', 'business'),
            ('sport', 'elegant'), ('sport', 'formal'), ('sport', 'business'),
            ('casual', 'formal'), ('casual', 'elegant'), ('casual', 'business'),
            ('athletic', 'elegant'), ('athletic', 'formal'),
            ('sneaker', 'suit'), ('sneaker', 'formal'),
        ]

        for kw1, kw2 in keyword_pairs:
            if kw1 in comment_lower and kw2 in comment_lower:
                incompatible_pairs.append(tuple(sorted([kw1, kw2])))

        return list(set(incompatible_pairs))

    def _extract_compatible_combinations(self, comment, products):

        if not comment:
            return []

        compatible_pairs = []
        comment_lower = comment.lower()

        bhs_patterns = [
            r'(\w+)\s+ide\s+(?:uz|sa|s)\s+(\w+)',
            r'(\w+)\s+i\s+(\w+)\s+idu\s+(?:zajedno|skupa|dobro)',
            r'(\w+)\s+se\s+slaze\s+(?:sa|s)\s+(\w+)',
            r'(\w+)\s+pasuje\s+(?:uz|sa|s)\s+(\w+)',
            r'(\w+)\s+odgovara\s+(?:uz|sa|s)\s+(\w+)',
            r'(\w+)\s+pristaje\s+(?:uz|sa|s)\s+(\w+)',
        ]

        en_patterns = [
            r'(\w+)\s+goes?\s+well\s+with\s+(\w+)',
            r'(\w+)\s+and\s+(\w+)\s+(?:go|match|work)\s+well',
            r'(\w+)\s+matches?\s+well\s+with\s+(\w+)',
            r'(\w+)\s+works?\s+well\s+with\s+(\w+)',
            r'(\w+)\s+is\s+compatible\s+with\s+(\w+)',
        ]

        all_patterns = bhs_patterns + en_patterns

        for pattern in all_patterns:
            matches = re.finditer(pattern, comment_lower)
            for match in matches:
                item1 = match.group(1).strip()
                item2 = match.group(2).strip()
                if item1 and item2 and len(item1) > 2 and len(item2) > 2:
                    compatible_pairs.append(tuple(sorted([item1, item2])))

        product_names = [p.get('name', '').lower() for p in products]
        product_categories = [p.get('category', '').lower() for p in products]
        product_styles = []
        for p in products:
            if 'styleTags' in p:
                product_styles.extend([t.get('value', '').lower() for t in p['styleTags']])

        positive_phrases = [
            'ide uz', 'idu zajedno', 'se slaže', 'pašuje', 'odgovara', 'pristaje',
            'dobro', 'odlično', 'super', 'savršeno', 'volim', 'sviđa',
            'goes well', 'go well', 'matches well', 'works well', 'compatible',
            'good', 'great', 'perfect', 'excellent', 'love', 'like'
        ]

        for pos_phrase in positive_phrases:
            if pos_phrase in comment_lower:
                mentioned_items = []
                for name in product_names:
                    name_words = name.split()
                    for word in name_words:
                        if len(word) > 3 and word in comment_lower:
                            mentioned_items.append(word)
                    if name in comment_lower:
                        mentioned_items.append(name)
                for cat in product_categories:
                    if cat in comment_lower:
                        mentioned_items.append(cat)
                for style in product_styles:
                    if style in comment_lower:
                        mentioned_items.append(style)

                mentioned_items = list(set(mentioned_items))
                for i, item1 in enumerate(mentioned_items):
                    for item2 in mentioned_items[i+1:]:
                        if item1 != item2 and len(item1) > 2 and len(item2) > 2:
                            compatible_pairs.append(tuple(sorted([item1, item2])))

        return list(set(compatible_pairs))

    def train_from_dataset(self, dataset):

        if not dataset:
            return

        print(f"Training agent with {len(dataset)} samples from dataset")

        for sample in dataset:
            self.learn(sample)

        self._fit_vectorizer()
        print(f"Training complete. Total samples: {self.training_samples_count}")

    def get_learning_stats(self):

        return {
            'training_samples': self.training_samples_count,
            'unique_users': len(self.user_preferences),
            'knowledge_base_size': len(self.knowledge_base),
            'vectorizer_vocabulary_size': len(self.vectorizer.vocabulary_) if hasattr(self.vectorizer, 'vocabulary_') else 0
        }
